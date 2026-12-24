using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Services.Interfaces;

public interface IJobExtractionAiService
{
    Task<List<JobPostingDto>> ExtractAsync(
        CompanyDocument company,
        List<ParallelSearchResultDto> rawResults,
        string jobTitle,
        string skills,
        IReadOnlyCollection<string> cities,
        CancellationToken cancellationToken);
}