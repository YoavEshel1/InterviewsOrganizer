using System.Text.Json.Serialization;

namespace InterviewsOrganizer.Shared.Models;

public record JobPostingDto(
    [property: JsonPropertyName("companyId")] string CompanyId,
    [property: JsonPropertyName("companyName")] string CompanyName,
    [property: JsonPropertyName("companyLogoUrl")] string? CompanyLogoUrl,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("location")] string Location,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("summary")] string Summary,
    [property: JsonPropertyName("requirements")] List<string> Requirements,
    [property: JsonPropertyName("seniority")] string? Seniority,
    [property: JsonPropertyName("isFromCache")] bool IsFromCache
);