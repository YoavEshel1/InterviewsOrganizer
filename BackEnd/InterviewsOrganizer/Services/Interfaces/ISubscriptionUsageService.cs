namespace InterviewsOrganizer.Services.Interfaces;

public interface ISubscriptionUsageService
{
    /// <summary>
    /// Returns the current billing-period usage snapshot for the given user, including the
    /// remaining quota (null when the user is quota-exempt, meaning unlimited).
    /// </summary>
    Task<Models.DTOs.SubscriptionUsageDto> GetUsageAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the remaining company-scan quota for the current billing period, or null when the
    /// user is quota-exempt (unlimited).
    /// </summary>
    Task<int?> GetRemainingQuotaAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically increments the current billing-period usage counters for the user.
    /// CompaniesScanned is always incremented (even for quota-exempt users, so real usage stays
    /// measurable); CacheHits is incremented only when <paramref name="isFromCache"/> is true.
    /// </summary>
    Task IncrementUsageAsync(string userId, bool isFromCache, CancellationToken cancellationToken);
}
