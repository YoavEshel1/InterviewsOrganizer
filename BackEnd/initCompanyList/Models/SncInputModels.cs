using System.Text.Json.Serialization;

namespace InitCompanyList.Models;

/// <summary>
/// Root wrapper for the raw Startup Nation Central (SNC) JSON export files.
/// </summary>
public record SncRootResponse(
    [property: JsonPropertyName("results")] List<SncCompanyRaw> Results);

/// <summary>
/// A single raw company record as it appears in the SNC JSON export, before enrichment.
/// </summary>
public record SncCompanyRaw(
    [property: JsonPropertyName("urlname")] string? UrlName,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("oneliner")] string? Oneliner,
    [property: JsonPropertyName("website")] string? Website,
    [property: JsonPropertyName("founded_year")] int? FoundedYear,
    [property: JsonPropertyName("employees")] string? Employees,
    [property: JsonPropertyName("raised")] long? Raised,
    [property: JsonPropertyName("stage")] string? Stage,
    [property: JsonPropertyName("primary_sector")] string? PrimarySector,
    [property: JsonPropertyName("logourl")] string? LogoUrl
);
