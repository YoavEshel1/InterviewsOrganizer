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
    private const int BatchSize = 10;

    private readonly ICompanyCatalogRepository _companyCatalogRepository;
    private readonly IJobSearchCacheRepository _jobSearchCacheRepository;
    private readonly IParallelJobSearchService _parallelJobSearchService;
    private readonly IJobExtractionAiService _jobExtractionAiService;

    public JobDiscoveryService(
        ICompanyCatalogRepository companyCatalogRepository,
        IJobSearchCacheRepository jobSearchCacheRepository,
        IParallelJobSearchService parallelJobSearchService,
        IJobExtractionAiService jobExtractionAiService)
    {
        _companyCatalogRepository = companyCatalogRepository;
        _jobSearchCacheRepository = jobSearchCacheRepository;
        _parallelJobSearchService = parallelJobSearchService;
        _jobExtractionAiService = jobExtractionAiService;
    }

    public async IAsyncEnumerable<JobSearchStreamEventDto> SearchStreamAsync(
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
        var companiesScanned = 0;
        var jobsFound = 0;
        var offset = 0;
        var hasMore = true;

        while (jobsFound < targetJobs && companiesScanned < maxCompanies && !cancellationToken.IsCancellationRequested)
        {
            var currentBatchSize = Math.Min(BatchSize, maxCompanies - companiesScanned);
            var companies = await _companyCatalogRepository.GetCandidatesByCitiesAsync(
                normalizedCities,
                excludeCompanyIds,
                offset,
                currentBatchSize,
                cancellationToken);

            if (companies.Count == 0)
            {
                hasMore = false;
                break;
            }

            offset += companies.Count;

            foreach (var company in companies)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    hasMore = jobsFound < targetJobs;
                    break;
                }

                companiesScanned++;

                var cached = await _jobSearchCacheRepository.GetAsync(company.Id, queryHash, cancellationToken);
                if (cached is not null)
                {
                    var cachedJobs = cached.Jobs
                        .Select(job => job with { IsFromCache = true })
                        .ToList();

                    jobsFound += cachedJobs.Count;

                    yield return new JobsStreamEventDto(
                        CompanyId: company.Id,
                        CompanyName: company.Name,
                        Jobs: cachedJobs,
                        IsFromCache: true);

                    yield return new ProgressStreamEventDto(companiesScanned, jobsFound, maxCompanies);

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
        }

        yield return new DoneStreamEventDto(
            CompaniesScanned: companiesScanned,
            JobsFound: jobsFound,
            MaxCompanies: maxCompanies,
            HasMore: hasMore && jobsFound < targetJobs && companiesScanned < maxCompanies);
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