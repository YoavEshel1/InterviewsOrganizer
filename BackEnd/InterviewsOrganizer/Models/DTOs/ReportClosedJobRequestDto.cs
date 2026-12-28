namespace InterviewsOrganizer.Models.DTOs;

/// <summary>
/// Request body for POST /api/jobs/report-closed. QueryHash is optional: when supplied by the
/// client, it allows the server to use a fast single-partition point read/update instead of a
/// cross-partition query across the shared job_search_cache container.
/// </summary>
public record ReportClosedJobRequestDto(
    string CompanyId,
    string JobUrl,
    string? QueryHash = null);
