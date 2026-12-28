using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Repositories.Interfaces;
using InterviewsOrganizer.Services.Interfaces;
using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Services;

public class JobDiscoveryService : IJobDiscoveryService
{
    private const int CacheTtlSeconds = 604800;

    private readonly ICompanyCatalogRepository _companyCatalogRepository;
    private readonly IJobSearchCacheRepository _jobSearchCacheRepository;
    private readonly IUserCompanySearchHistoryRepository _userCompanySearchHistoryRepository;
    private readonly IParallelJobSearchService _parallelJobSearchService;
    private readonly IJobExtractionAiService _jobExtractionAiService;
    private readonly ISubscriptionUsageService _subscriptionUsageService;

    public JobDiscoveryService(
        ICompanyCatalogRepository companyCatalogRepository,
        IJobSearchCacheRepository jobSearchCacheRepository,
        IUserCompanySearchHistoryRepository userCompanySearchHistoryRepository,
        IParallelJobSearchService parallelJobSearchService,
        IJobExtractionAiService jobExtractionAiService,
        ISubscriptionUsageService subscriptionUsageService)
    {
        _companyCatalogRepository = companyCatalogRepository;
        _jobSearchCacheRepository = jobSearchCacheRepository;
        _userCompanySearchHistoryRepository = userCompanySearchHistoryRepository;
        _parallelJobSearchService = parallelJobSearchService;
        _jobExtractionAiService = jobExtractionAiService;
        _subscriptionUsageService = subscriptionUsageService;
    }

    public async IAsyncEnumerable<JobSearchStreamEventDto> SearchStreamAsync(
        string userId,
        IReadOnlyCollection<string> cities,
        string jobTitle,
        string skills,
        int targetJobs,
        int maxCompanies,
        IReadOnlyCollection<string> excludeCompanyIds,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var normalizedCities = cities
            .Where(city => !string.IsNullOrWhiteSpace(city))
            .Select(city => city.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var queryHash = ComputeQueryHash(normalizedCities, jobTitle, skills);

        var remainingQuota = await _subscriptionUsageService.GetRemainingQuotaAsync(userId, cancellationToken);
        if (remainingQuota.HasValue)
        {
            if (remainingQuota.Value <= 0)
            {
                // Quota is exhausted for the current billing period: emit a clean done event
                // without scanning any companies.
                yield return new DoneStreamEventDto(
                    CompaniesScanned: 0,
                    JobsFound: 0,
                    MaxCompanies: maxCompanies,
                    HasMore: false);
                yield break;
            }

            maxCompanies = Math.Min(maxCompanies, remainingQuota.Value);
        }

        // Fetch every matching candidate once (no Cosmos-side pagination) so we can apply our own
        // per-user rotation ordering below instead of relying on the shared/global LastSearchedUtc.
        var allCandidates = await _companyCatalogRepository.GetCandidatesByCitiesAsync(
            normalizedCities,
            excludeCompanyIds,
            offset: 0,
            limit: int.MaxValue,
            cancellationToken);

        var scannedMap = await _userCompanySearchHistoryRepository.GetScannedMapAsync(userId, queryHash, cancellationToken);

        // Never-scanned-by-this-user companies come first; already-scanned companies come next,
        // ordered oldest-scanned first, so the rotation only wraps around once everything matching
        // has been scanned by this user for this query.
        var orderedCandidates = allCandidates
            .OrderBy(company => scannedMap.ContainsKey(company.Id) ? 1 : 0)
            .ThenBy(company => scannedMap.TryGetValue(company.Id, out var lastScanned) ? lastScanned : DateTime.MinValue)
            .ThenBy(company => company.Id, StringComparer.Ordinal)
            .ToList();

        var companiesToProcess = orderedCandidates.Take(maxCompanies).ToList();

        var companiesScanned = 0;
        var jobsFound = 0;
        var processedCompanyIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var company in companiesToProcess)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            companiesScanned++;
            processedCompanyIds.Add(company.Id);

            var cached = await _jobSearchCacheRepository.GetAsync(company.Id, queryHash, cancellationToken);
            if (cached is not null)
            {
                // Re-apply enrichment from the current CompanyDocument on every cache hit, so cached
                // jobs always reflect up-to-date company info (e.g. a DescriptionHe translation that
                // was populated after the jobs were originally cached).
                var cachedJobs = cached.Jobs
                    .Select(job => CompanyEnrichmentMapper.ApplyEnrichment(job with { IsFromCache = true }, company))
                    .ToList();

                jobsFound += cachedJobs.Count;

                yield return new JobsStreamEventDto(
                    CompanyId: company.Id,
                    CompanyName: company.Name,
                    Jobs: cachedJobs,
                    IsFromCache: true);

                yield return new ProgressStreamEventDto(companiesScanned, jobsFound, maxCompanies);

                await _userCompanySearchHistoryRepository.UpsertScannedAsync(
                    userId,
                    queryHash,
                    company.Id,
                    DateTime.UtcNow,
                    cancellationToken);

                await _subscriptionUsageService.IncrementUsageAsync(userId, isFromCache: true, cancellationToken);

                if (jobsFound >= targetJobs || companiesScanned >= maxCompanies)
                {
                    break;
                }

                continue;
            }

            var rawSearchResults = await _parallelJobSearchService.SearchAsync(company, jobTitle, skills, cancellationToken);
            var extractedJobs = await _jobExtractionAiService.ExtractAsync(
                company,
                rawSearchResults,
                jobTitle,
                skills,
                normalizedCities,
                cancellationToken);

            var cacheDocument = new JobSearchCacheDocument(
                Id: BuildCacheId(company.Id, queryHash),
                CompanyId: company.Id,
                QueryHash: queryHash,
                Jobs: extractedJobs,
                SearchedAtUtc: DateTime.UtcNow,
                Ttl: CacheTtlSeconds);

            await _jobSearchCacheRepository.UpsertAsync(cacheDocument, cancellationToken);
            await _companyCatalogRepository.UpdateLastSearchedUtcAsync(
                company.Id,
                company.CountryCode,
                DateTime.UtcNow,
                cancellationToken);

            await _userCompanySearchHistoryRepository.UpsertScannedAsync(
                userId,
                queryHash,
                company.Id,
                DateTime.UtcNow,
                cancellationToken);

            await _subscriptionUsageService.IncrementUsageAsync(userId, isFromCache: false, cancellationToken);

            jobsFound += extractedJobs.Count;

            yield return new JobsStreamEventDto(
                CompanyId: company.Id,
                CompanyName: company.Name,
                Jobs: extractedJobs,
                IsFromCache: false);

            yield return new ProgressStreamEventDto(companiesScanned, jobsFound, maxCompanies);

            if (jobsFound >= targetJobs || companiesScanned >= maxCompanies)
            {
                break;
            }
        }

        // "More to scan" means there's at least one company this user has never scanned for this
        // query that wasn't reached in this run. Once every matching company has been scanned at
        // least once, hasMore is false (the next search will start wrapping around to the oldest).
        var hasMore = orderedCandidates.Any(
            company => !processedCompanyIds.Contains(company.Id) && !scannedMap.ContainsKey(company.Id));

        yield return new DoneStreamEventDto(
            CompaniesScanned: companiesScanned,
            JobsFound: jobsFound,
            MaxCompanies: maxCompanies,
            HasMore: hasMore);
    }

    private static string ComputeQueryHash(
        IReadOnlyCollection<string> cities,
        string jobTitle,
        string skills)
    {
        var canonicalCities = cities
            .Select(city => city.Trim().ToLowerInvariant())
            .OrderBy(city => city, StringComparer.Ordinal)
            .ToArray();

        var canonical = string.Join("|", canonicalCities)
            + "::"
            + jobTitle.Trim().ToLowerInvariant()
            + "::"
            + skills.Trim().ToLowerInvariant();

        var bytes = Encoding.UTF8.GetBytes(canonical);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string BuildCacheId(string companyId, string queryHash) => $"{companyId}_{queryHash}";
}