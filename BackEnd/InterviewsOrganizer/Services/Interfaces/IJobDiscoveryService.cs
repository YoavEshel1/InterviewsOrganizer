using InterviewsOrganizer.Models.DTOs;

namespace InterviewsOrganizer.Services.Interfaces;

public interface IJobDiscoveryService
{
    IAsyncEnumerable<JobSearchStreamEventDto> SearchStreamAsync(
        string userId,
        IReadOnlyCollection<string> cities,
        string jobTitle,
        string skills,
        int targetJobs,
        int maxCompanies,
        IReadOnlyCollection<string> excludeCompanyIds,
        CancellationToken cancellationToken);
}