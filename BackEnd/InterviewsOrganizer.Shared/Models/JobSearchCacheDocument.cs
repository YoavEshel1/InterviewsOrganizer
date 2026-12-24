using System.Text.Json.Serialization;

namespace InterviewsOrganizer.Shared.Models;

public record JobSearchCacheDocument(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("companyId")] string CompanyId,
    [property: JsonPropertyName("queryHash")] string QueryHash,
    [property: JsonPropertyName("jobs")] List<JobPostingDto> Jobs,
    [property: JsonPropertyName("searchedAtUtc")] DateTime SearchedAtUtc,
    [property: JsonPropertyName("ttl")] int Ttl
);