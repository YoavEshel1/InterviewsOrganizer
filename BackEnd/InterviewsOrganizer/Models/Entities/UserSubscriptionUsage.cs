namespace InterviewsOrganizer.Models.Entities
{
    /// <summary>
    /// Tracks, per user and per billing period, how many companies have been scanned and how many
    /// of those scans were served from the shared Cosmos DB job_search_cache. Used to enforce the
    /// monthly company-scan quota and to measure usage even for quota-exempt (test/admin) users.
    /// </summary>
    public class UserSubscriptionUsage
    {
        public Guid Id { get; set; }
        public required string UserId { get; set; }
        public DateTime PeriodStartUtc { get; set; }
        public DateTime PeriodEndUtc { get; set; }
        public int CompaniesScanned { get; set; }
        public int CacheHits { get; set; }
    }
}
