using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Models.DTOs;

public abstract record JobSearchStreamEventDto(string Type);

public record JobsStreamEventDto(
    string CompanyId,
    string CompanyName,
    List<JobPostingDto> Jobs,
    bool IsFromCache
) : JobSearchStreamEventDto("jobs");

public record ProgressStreamEventDto(
    int CompaniesScanned,
    int JobsFound,
    int MaxCompanies
) : JobSearchStreamEventDto("progress");

public record DoneStreamEventDto(
    int CompaniesScanned,
    int JobsFound,
    int MaxCompanies,
    bool HasMore
) : JobSearchStreamEventDto("done");