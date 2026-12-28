using System.ClientModel;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using InitCompanyList.Data;
using InitCompanyList.Models;
using InitCompanyList.Services;
using InterviewsOrganizer.Shared.Models;

namespace InitCompanyList.Pipeline;

/// <summary>
/// Orchestrates the end-to-end company import pipeline: reads SNC JSON files (or the
/// failed-records log in <c>--retry-failed</c> mode), verifies and enriches each company, uploads
/// its logo, upserts the result to Cosmos DB, and maintains the checkpoint and failure logs. Trips
/// a circuit breaker after a configurable number of consecutive failures.
/// </summary>
public class CompanyImportRunner
{
    private const int MaxConsecutiveFailures = 20;
    private static readonly TimeSpan FreshnessWindow = TimeSpan.FromDays(7);

    private readonly string _inputDirectory;
    private readonly WebsiteScraperService _scraper;
    private readonly CompanyAiEnrichmentService _aiEnrichment;
    private readonly AzureStorageService _storage;
    private readonly CheckpointAndLogService _checkpointAndLog;

    private int _consecutiveFailures;
    private readonly CancellationTokenSource _circuitBreakerCts = new();
    private bool _forceRefresh;

    // Idempotency lookups: normalized domain/name -> (existing document id, last update timestamp).
    private readonly ConcurrentDictionary<string, (string Id, DateTimeOffset LastUpdatedUtc)> _domainLookup = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, (string Id, DateTimeOffset LastUpdatedUtc)> _nameLookup = new(StringComparer.OrdinalIgnoreCase);

    public CompanyImportRunner(
        string inputDirectory,
        WebsiteScraperService scraper,
        CompanyAiEnrichmentService aiEnrichment,
        AzureStorageService storage,
        CheckpointAndLogService checkpointAndLog)
    {
        _inputDirectory = inputDirectory;
        _scraper = scraper;
        _aiEnrichment = aiEnrichment;
        _storage = storage;
        _checkpointAndLog = checkpointAndLog;
    }

    /// <summary>
    /// Runs the import pipeline. If <paramref name="retryFailedMode"/> is set, reprocesses only
    /// the records previously logged to <c>_failed_records.jsonl</c>; otherwise processes all SNC
    /// JSON files in the input directory, resuming from the last saved checkpoint.
    /// </summary>
    public async Task RunAsync(bool retryFailedMode, bool forceRefresh = false)
    {
        var ct = _circuitBreakerCts.Token;
        _forceRefresh = forceRefresh;

        await LoadExistingCompanyLookupsAsync(ct);

        if (retryFailedMode && File.Exists(_checkpointAndLog.FailedFilePath))
        {
            await RunRetryFailedModeAsync(ct);
            return;
        }

        await RunStandardModeAsync(ct);
    }

    /// <summary>
    /// Loads a lightweight projection of all existing company documents from Cosmos DB and
    /// populates the in-memory normalized domain/name lookup dictionaries, so subsequent
    /// processing can decide whether to skip, update in place, or insert new records.
    /// </summary>
    private async Task LoadExistingCompanyLookupsAsync(CancellationToken ct)
    {
        var existing = await _storage.GetExistingCompanyLookupsAsync(ct);

        foreach (var item in existing)
        {
            if (!string.IsNullOrWhiteSpace(item.NormalizedDomain))
            {
                _domainLookup[item.NormalizedDomain] = (item.Id, item.LastUpdatedUtc);
            }

            if (!string.IsNullOrWhiteSpace(item.NormalizedName))
            {
                _nameLookup[item.NormalizedName] = (item.Id, item.LastUpdatedUtc);
            }
        }

        Console.WriteLine($"Loaded {existing.Count} existing company lookups ({_domainLookup.Count} domains, {_nameLookup.Count} names).");
    }

    private async Task RunRetryFailedModeAsync(CancellationToken ct)
    {
        Console.WriteLine("Running in --retry-failed mode...");

        var failedFilePath = _checkpointAndLog.FailedFilePath;
        var lines = await File.ReadAllLinesAsync(failedFilePath);
        var tempRetryFilePath = failedFilePath + ".retrying";
        File.Move(failedFilePath, tempRetryFilePath, overwrite: true);

        for (int i = 0; i < lines.Length; i++)
        {
            if (ct.IsCancellationRequested) break;

            var entry = JsonSerializer.Deserialize<FailedRecordEntry>(lines[i]);
            if (entry?.RawCompany is null) continue;

            await ProcessSingleCompanyAsync(entry.RawCompany, "RETRY_FILE", i, ct);
        }

        File.Delete(tempRetryFilePath);
    }

    private async Task RunStandardModeAsync(CancellationToken ct)
    {
        var checkpoint = _checkpointAndLog.LoadCheckpoint();

        var jsonFiles = Directory.GetFiles(_inputDirectory, "*.json")
            .Where(f => !Path.GetFileName(f).StartsWith('_'))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        bool reachedCheckpointFile = string.IsNullOrEmpty(checkpoint.LastCompletedFile);

        foreach (var filePath in jsonFiles)
        {
            var fileName = Path.GetFileName(filePath);

            if (!reachedCheckpointFile)
            {
                if (fileName.Equals(checkpoint.LastCompletedFile, StringComparison.OrdinalIgnoreCase))
                    reachedCheckpointFile = true;
                else
                    continue;
            }

            Console.WriteLine($"Processing file: {fileName}");
            var rawJson = await File.ReadAllTextAsync(filePath);
            var root = JsonSerializer.Deserialize<SncRootResponse>(rawJson);
            if (root?.Results is null) continue;

            int startIndex = (fileName == checkpoint.CurrentFile) ? checkpoint.CurrentRecordIndex : 0;

            for (int i = startIndex; i < root.Results.Count; i++)
            {
                if (ct.IsCancellationRequested)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"\n[STOPPED] Reached {MaxConsecutiveFailures} consecutive failures!");
                    Console.WriteLine($"Stopped at File: {fileName}, Record Index: {i} ({root.Results[i].Name})");
                    Console.ResetColor();
                    await _checkpointAndLog.SaveCheckpointAsync(new CheckpointState(checkpoint.LastCompletedFile, fileName, i));
                    return;
                }

                await ProcessSingleCompanyAsync(root.Results[i], fileName, i, ct);
                await _checkpointAndLog.SaveCheckpointAsync(new CheckpointState(checkpoint.LastCompletedFile, fileName, i + 1));
            }

            checkpoint = new CheckpointState(fileName, "", 0);
            await _checkpointAndLog.SaveCheckpointAsync(checkpoint);
        }

        Console.WriteLine("Import completed successfully!");
    }

    private async Task ProcessSingleCompanyAsync(SncCompanyRaw raw, string fileName, int recordIndex, CancellationToken ct)
    {
        try
        {
            // Step A: Clean the URL and check whether the site is reachable.
            var cleanedUrl = _scraper.CleanIncomingUrl(raw.Website);
            var siteCheck = await _scraper.CheckWebsiteAndExtractSnippetAsync(cleanedUrl, ct);

            if (!siteCheck.IsAlive || string.IsNullOrWhiteSpace(siteCheck.FinalUrl))
            {
                await _checkpointAndLog.AppendSkippedInactiveAsync(new { raw.Name, raw.Website, Reason = "Website unreachable or dead" });
                Interlocked.Exchange(ref _consecutiveFailures, 0); // Expected skip, not a failure.
                return;
            }

            // Step A.1: Determine identity (normalized domain, with normalized name as fallback) and
            // check whether a matching company already exists and is still fresh, to avoid redundant
            // AI enrichment costs.
            var normalizedDomain = ExtractNormalizedDomain(siteCheck.FinalUrl ?? raw.Website);
            var normalizedName = Slugify(raw.Name);

            (string Id, DateTimeOffset LastUpdatedUtc)? existingMatch = null;
            if (!string.IsNullOrWhiteSpace(normalizedDomain) && _domainLookup.TryGetValue(normalizedDomain, out var domainMatch))
            {
                existingMatch = domainMatch;
            }
            else if (_nameLookup.TryGetValue(normalizedName, out var nameMatch))
            {
                existingMatch = nameMatch;
            }

            if (existingMatch is not null && !_forceRefresh && (DateTimeOffset.UtcNow - existingMatch.Value.LastUpdatedUtc) < FreshnessWindow)
            {
                Console.WriteLine($"[SKIP FRESH] {raw.Name}");
                Interlocked.Exchange(ref _consecutiveFailures, 0); // Expected skip, not a failure.
                return;
            }

            // Step B: Call Azure OpenAI with Structured Outputs for enrichment. The website was
            // already confirmed reachable in Step A, which is treated as the authoritative signal
            // that the company is active; the AI's own isActive judgment is unreliable (it has
            // repeatedly flagged well-known, clearly active companies as inactive) and is therefore
            // no longer used to skip records. It is still logged for visibility/diagnostics only.
            var aiResult = await _aiEnrichment.EnrichAsync(raw, siteCheck, IsraelCitiesGeoLookup.Cities.Keys, ct);

            if (!aiResult.IsActive)
            {
                Console.WriteLine($"[INFO] AI flagged '{raw.Name}' as inactive, but website is reachable; proceeding anyway.");
            }

            // Step C: Map AI-returned Israeli cities to coordinates.
            var rawCities = aiResult.IsraeliCities ?? [];
            var locations = rawCities
                .Where(c => IsraelCitiesGeoLookup.Cities.ContainsKey(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(c => new CompanyLocation(c, IsraelCitiesGeoLookup.Cities[c].Lat, IsraelCitiesGeoLookup.Cities[c].Lng))
                .ToList();

            if (locations.Count == 0)
            {
                var unmatchedCities = rawCities.Count == 0 ? "(none)" : string.Join(", ", rawCities);
                Console.WriteLine($"[DEBUG] '{raw.Name}': no matched locations. AI returned cities: {unmatchedCities}");
            }

            // Step D: Reuse the existing document id when updating a known company; otherwise
            // generate a new one. Then upload the (possibly refreshed) logo to Blob Storage.
            var newId = existingMatch?.Id ?? Guid.CreateVersion7().ToString();
            var uploadedLogoUrl = await _storage.UploadLogoToBlobAsync(raw.LogoUrl, newId, ct);

            var finalWebsite = !string.IsNullOrWhiteSpace(aiResult.UpdatedWebsite)
                ? aiResult.UpdatedWebsite
                : siteCheck.FinalUrl;

            var now = DateTimeOffset.UtcNow;
            var document = new CompanyDocument(
                Id: newId,
                CountryCode: "IL",
                UrlName: raw.UrlName ?? normalizedName,
                Name: raw.Name,
                Description: !string.IsNullOrWhiteSpace(aiResult.Description) ? aiResult.Description : raw.Oneliner,
                DescriptionHe: null, // populated later by a separate Hebrew-translation batch job
                Website: finalWebsite,
                CareersUrl: null,
                LogoUrl: uploadedLogoUrl,
                Sector: !string.IsNullOrWhiteSpace(aiResult.Sector) ? aiResult.Sector : (raw.PrimarySector ?? "Other"),
                Stage: !string.IsNullOrWhiteSpace(aiResult.Stage) ? aiResult.Stage : raw.Stage,
                Employees: !string.IsNullOrWhiteSpace(aiResult.EmployeesRange) ? aiResult.EmployeesRange : raw.Employees,
                FoundedYear: aiResult.FoundedYear ?? raw.FoundedYear,
                RaisedUsd: aiResult.RaisedUsd ?? raw.Raised,
                AcquiredBy: aiResult.AcquiredBy,
                Locations: locations,
                LastVerifiedAt: now,
                NormalizedDomain: normalizedDomain,
                NormalizedName: normalizedName,
                LastUpdatedUtc: now,
                Address: aiResult.Address ?? [],
                LastSearchedUtc: null
            );

            await _storage.UpsertCompanyAsync(document, ct);

            // Keep the in-memory lookups current so later records in this same run see the
            // freshest state (e.g. duplicate entries within the same import batch).
            if (!string.IsNullOrWhiteSpace(normalizedDomain))
            {
                _domainLookup[normalizedDomain] = (document.Id, document.LastUpdatedUtc);
            }
            _nameLookup[normalizedName] = (document.Id, document.LastUpdatedUtc);

            Interlocked.Exchange(ref _consecutiveFailures, 0);
            Console.WriteLine($"[OK] {document.Name} -> Cities: {string.Join(", ", locations.Select(l => l.City))}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            int currentFailures = Interlocked.Increment(ref _consecutiveFailures);

            Console.ForegroundColor = ConsoleColor.Red;
            var statusPart = ex is ClientResultException clientEx ? $" HTTP {clientEx.Status} -" : string.Empty;
            Console.WriteLine($"[FAIL #{currentFailures}]{statusPart} {raw.Name}: {ex.Message}");
            Console.ResetColor();

            var failedEntry = new FailedRecordEntry(fileName, recordIndex, ex.Message, DateTimeOffset.UtcNow, raw);
            await _checkpointAndLog.AppendFailedRecordAsync(failedEntry);

            if (currentFailures >= MaxConsecutiveFailures)
            {
                _circuitBreakerCts.Cancel();
            }
        }
        finally
        {
            // Small pacing delay between companies to avoid bursting past the
            // Azure OpenAI tokens-per-minute rate limit.
            if (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(200, ct);
                }
                catch (OperationCanceledException)
                {
                    // Ignore: circuit breaker or external cancellation already in progress.
                }
            }
        }
    }

    private static string Slugify(string text) =>
        Regex.Replace(text.ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');

    /// <summary>
    /// Extracts a normalized (lowercase, "www."-stripped) host name from a URL, used as the
    /// primary identity key for idempotent company matching. Returns <c>null</c> if the URL is
    /// missing or cannot be parsed as an absolute URI.
    /// </summary>
    private static string? ExtractNormalizedDomain(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        var candidate = url.Contains("://", StringComparison.Ordinal) ? url : $"https://{url}";
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)) return null;

        var host = uri.Host.ToLowerInvariant();
        return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
    }
}
