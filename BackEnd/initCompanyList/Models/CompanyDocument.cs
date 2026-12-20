using System.Text.Json.Serialization;

namespace InitCompanyList.Models;

/// <summary>
/// A normalized Israeli city name mapped to its geographic coordinates.
/// </summary>
public record CompanyLocation(string City, double Lat, double Lng);

/// <summary>
/// The enriched company document persisted to Cosmos DB (partitioned by <c>/countryCode</c>).
/// </summary>
public record CompanyDocument(
    [property: JsonPropertyName("id")] string Id,
    string CountryCode,
    string UrlName,
    string Name,
    string? Description,
    string? Website,
    string? CareersUrl,
    string? LogoUrl,
    string Sector,
    string? Stage,
    string? Employees,
    int? FoundedYear,
    long? RaisedUsd,
    string? AcquiredBy,
    List<CompanyLocation> Locations,
    DateTimeOffset LastVerifiedAt,
    string? NormalizedDomain,
    string NormalizedName,
    DateTimeOffset LastUpdatedUtc,
    [property: JsonPropertyName("address")] List<string> Address
);

/// <summary>
/// Lightweight projection used to build the in-memory idempotency lookup dictionaries without
/// fetching full company documents from Cosmos DB.
/// </summary>
public record CompanyLookupProjection(
    [property: JsonPropertyName("id")] string Id,
    string? NormalizedDomain,
    string? NormalizedName,
    DateTimeOffset LastUpdatedUtc
);

/// <summary>
/// Strongly-typed result of the Azure OpenAI Structured Outputs enrichment call for a single company.
/// </summary>
public record AiCompanyEnrichment(
    bool IsActive,
    string Description,
    string? UpdatedWebsite,
    string Sector,
    string? Stage,
    string? EmployeesRange,
    int? FoundedYear,
    long? RaisedUsd,
    string? AcquiredBy,
    List<string> IsraeliCities,
    List<string> Address
);
