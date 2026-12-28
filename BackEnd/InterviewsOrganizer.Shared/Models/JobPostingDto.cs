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
    [property: JsonPropertyName("isFromCache")] bool IsFromCache,
    [property: JsonPropertyName("companyWebsiteUrl")] string? CompanyWebsiteUrl = null,
    [property: JsonPropertyName("companyDescription")] string? CompanyDescription = null,
    [property: JsonPropertyName("companyDescriptionHe")] string? CompanyDescriptionHe = null,
    [property: JsonPropertyName("companyAddress")] string? CompanyAddress = null,
    [property: JsonPropertyName("companyEmployeeCount")] string? CompanyEmployeeCount = null,
    [property: JsonPropertyName("companyLatitude")] double? CompanyLatitude = null,
    [property: JsonPropertyName("companyLongitude")] double? CompanyLongitude = null,
    [property: JsonPropertyName("googleMapsUrl")] string? GoogleMapsUrl = null,
    [property: JsonPropertyName("wazeUrl")] string? WazeUrl = null,
    [property: JsonPropertyName("workModel")] string? WorkModel = null,
    [property: JsonPropertyName("fullDescription")] string? FullDescription = null,
    [property: JsonPropertyName("updatedDate")] string? UpdatedDate = null
);