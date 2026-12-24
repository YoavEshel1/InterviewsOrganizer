using InterviewsOrganizer.Models.DTOs;

namespace InterviewsOrganizer.Services.Interfaces;

public interface IJobSearchRequestService
{
    JobSearchRequestResult ParseAndValidate(
        string cities,
        string jobTitle,
        string skills,
        int targetJobs,
        int maxCompanies,
        string? excludeCompanyIds);

    IAsyncEnumerable<JobSearchStreamEventDto> SearchStreamAsync(
        JobSearchRequestResult request,
        CancellationToken cancellationToken);
}
