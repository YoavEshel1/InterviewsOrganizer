namespace InterviewsOrganizer.Repositories.Interfaces;

public interface IUserCompanySearchHistoryRepository
{
    /// <summary>
    /// Loads the scan history for a given user+query as a map of CompanyId -> LastScannedUtc.
    /// </summary>
    Task<Dictionary<string, DateTime>> GetScannedMapAsync(
        string userId,
        string queryHash,
        CancellationToken cancellationToken);

    /// <summary>
    /// Records (or refreshes) that a company was just scanned by this user for this query.
    /// </summary>
    Task UpsertScannedAsync(
        string userId,
        string queryHash,
        string companyId,
        DateTime scannedAtUtc,
        CancellationToken cancellationToken);
}
