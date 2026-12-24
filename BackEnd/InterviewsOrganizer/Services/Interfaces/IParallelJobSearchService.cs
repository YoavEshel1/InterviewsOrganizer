using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Services.Interfaces;

public interface IParallelJobSearchService
{
    Task<List<ParallelSearchResultDto>> SearchAsync(
        CompanyDocument company,
        string jobTitle,
        string skills,
        CancellationToken cancellationToken);
}