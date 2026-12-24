using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Repositories.Interfaces;

public interface IJobSearchCacheRepository
{
    Task<JobSearchCacheDocument?> GetAsync(
        string companyId,
        string queryHash,
        CancellationToken cancellationToken);

    Task UpsertAsync(JobSearchCacheDocument document, CancellationToken cancellationToken);
}