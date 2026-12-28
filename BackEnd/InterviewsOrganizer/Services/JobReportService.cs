using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Repositories.Interfaces;
using InterviewsOrganizer.Services.Interfaces;

namespace InterviewsOrganizer.Services;

public class JobReportService : IJobReportService
{
    private readonly IJobSearchCacheRepository _jobSearchCacheRepository;

    public JobReportService(IJobSearchCacheRepository jobSearchCacheRepository)
    {
        _jobSearchCacheRepository = jobSearchCacheRepository;
    }

    public async Task<ReportClosedJobResponseDto> ReportClosedAsync(
        ReportClosedJobRequestDto request,
        CancellationToken cancellationToken)
    {
        var removedCount = await _jobSearchCacheRepository.RemoveJobAsync(
            request.CompanyId,
            request.JobUrl,
            request.QueryHash,
            cancellationToken);

        // Always report success: the goal of this endpoint is that the job is no longer in the
        // cache, which is true whether it was just removed or was already absent.
        return new ReportClosedJobResponseDto(RemovedCount: removedCount, Success: true);
    }
}
