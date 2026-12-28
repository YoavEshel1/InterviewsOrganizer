using InterviewsOrganizer.Models.DTOs;

namespace InterviewsOrganizer.Services.Interfaces;

public interface IJobReportService
{
    /// <summary>
    /// Removes a reported closed/filled job from the shared job_search_cache. Idempotent: returns
    /// a successful response with RemovedCount = 0 when the job is already absent from the cache.
    /// </summary>
    Task<ReportClosedJobResponseDto> ReportClosedAsync(
        ReportClosedJobRequestDto request,
        CancellationToken cancellationToken);
}
