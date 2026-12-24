namespace InterviewsOrganizer.Models.DTOs;

public class JobSearchRequestResult
{
    public bool IsValid { get; private init; }
    public string? ErrorMessage { get; private init; }
    public List<string> Cities { get; private init; } = [];
    public string JobTitle { get; private init; } = string.Empty;
    public string Skills { get; private init; } = string.Empty;
    public int TargetJobs { get; private init; }
    public int MaxCompanies { get; private init; }
    public List<string> ExcludeCompanyIds { get; private init; } = [];

    public static JobSearchRequestResult Invalid(string errorMessage) => new()
    {
        IsValid = false,
        ErrorMessage = errorMessage
    };

    public static JobSearchRequestResult Valid(
        List<string> cities,
        string jobTitle,
        string skills,
        int targetJobs,
        int maxCompanies,
        List<string> excludeCompanyIds) => new()
    {
        IsValid = true,
        Cities = cities,
        JobTitle = jobTitle,
        Skills = skills,
        TargetJobs = targetJobs,
        MaxCompanies = maxCompanies,
        ExcludeCompanyIds = excludeCompanyIds
    };
}
