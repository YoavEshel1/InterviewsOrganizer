using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Repositories.Interfaces;

public interface IJobSearchCacheRepository
{
    Task<JobSearchCacheDocument?> GetAsync(
        string companyId,
        string queryHash,
        CancellationToken cancellationToken);

    Task UpsertAsync(JobSearchCacheDocument document, CancellationToken cancellationToken);

    /// <summary>
    /// Removes any job entry matching <paramref name="jobUrl"/> (trimmed, case-insensitive) from the
    /// cached documents for <paramref name="companyId"/>. When <paramref name="queryHash"/> is
    /// provided, only that single partition/document is checked (fast path); otherwise every
    /// document for the company is found via a cross-partition query. Idempotent: returns 0 when no
    /// matching job is found.
    /// </summary>
    /// <returns>The total number of job entries removed across all affected documents.</returns>
    Task<int> RemoveJobAsync(
        string companyId,
        string jobUrl,
        string? queryHash,
        CancellationToken cancellationToken);
}