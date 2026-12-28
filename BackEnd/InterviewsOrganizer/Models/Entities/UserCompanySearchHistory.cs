namespace InterviewsOrganizer.Models.Entities
{
    /// <summary>
    /// Tracks, per user and per search query, which companies have already been scanned in the
    /// dynamic job discovery flow, so repeated searches continue with unscanned companies instead
    /// of always restarting from the same ones. This is intentionally per-user (unlike the shared
    /// Cosmos DB job_search_cache) so each user's search progress rotates independently.
    /// </summary>
    public class UserCompanySearchHistory
    {
        public Guid Id { get; set; }
        public required string UserId { get; set; }
        public required string QueryHash { get; set; }
        public required string CompanyId { get; set; }
        public DateTime LastScannedUtc { get; set; }
    }
}
