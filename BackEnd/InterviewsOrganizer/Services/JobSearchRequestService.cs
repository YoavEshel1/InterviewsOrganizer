using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Services.Interfaces;

namespace InterviewsOrganizer.Services;

public class JobSearchRequestService : IJobSearchRequestService
{
    private readonly IJobDiscoveryService _jobDiscoveryService;

    public JobSearchRequestService(IJobDiscoveryService jobDiscoveryService)
    {
        _jobDiscoveryService = jobDiscoveryService;
    }

    public JobSearchRequestResult ParseAndValidate(
        string cities,
        string jobTitle,
        string skills,
        int targetJobs,
        int maxCompanies,
        string? excludeCompanyIds)
    {
        var cityList = cities
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        if (cityList.Count == 0)
        {
            return JobSearchRequestResult.Invalid("At least one city is required.");
        }

        if (string.IsNullOrWhiteSpace(jobTitle))
        {
            return JobSearchRequestResult.Invalid("jobTitle is required.");
        }

        if (string.IsNullOrWhiteSpace(skills))
        {
            return JobSearchRequestResult.Invalid("skills is required.");
        }

        var resolvedTargetJobs = targetJobs <= 0 ? 30 : targetJobs;
        var resolvedMaxCompanies = maxCompanies <= 0 ? 50 : Math.Min(maxCompanies, 50);

        var excludedCompanyIdList = string.IsNullOrWhiteSpace(excludeCompanyIds)
            ? []
            : excludeCompanyIds
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        return JobSearchRequestResult.Valid(
            cityList,
            jobTitle,
            skills,
            resolvedTargetJobs,
            resolvedMaxCompanies,
            excludedCompanyIdList);
    }

    public IAsyncEnumerable<JobSearchStreamEventDto> SearchStreamAsync(
        string userId,
        JobSearchRequestResult request,
        CancellationToken cancellationToken)
    {
        return _jobDiscoveryService.SearchStreamAsync(
            userId,
            request.Cities,
            request.JobTitle,
            request.Skills,
            request.TargetJobs,
            request.MaxCompanies,
            request.ExcludeCompanyIds,
            cancellationToken);
    }
}
