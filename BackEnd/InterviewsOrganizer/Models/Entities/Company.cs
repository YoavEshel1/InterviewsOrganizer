namespace InterviewsOrganizer.Models.Entities
{
    public class Company : IAuditableEntity
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? CompanyInfo { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? LogoUrl { get; set; }
        public string? Address { get; set; }
        public required string UserId { get; set; }
        public List<Position>? Positions { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
    }
}
