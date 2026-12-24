namespace InitCompanyList.Models;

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