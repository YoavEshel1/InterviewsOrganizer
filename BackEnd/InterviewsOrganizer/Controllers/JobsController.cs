using System.Security.Claims;
using System.Text.Json;
using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;

namespace InterviewsOrganizer.Controllers;

[ApiController]
[Route("api/jobs")]
public class JobsController : ControllerBase
{
    // Each streamed event is serialized as camelCase JSON to match frontend expectations
    // (e.g. JobsStreamEventDto/ProgressStreamEventDto/DoneStreamEventDto).
    private static readonly JsonSerializerOptions SseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IJobSearchRequestService _jobSearchRequestService;
    private readonly ISubscriptionUsageService _subscriptionUsageService;
    private readonly IJobReportService _jobReportService;

    public JobsController(
        IJobSearchRequestService jobSearchRequestService,
        ISubscriptionUsageService subscriptionUsageService,
        IJobReportService jobReportService)
    {
        _jobSearchRequestService = jobSearchRequestService;
        _subscriptionUsageService = subscriptionUsageService;
        _jobReportService = jobReportService;
    }

    // Returns the current billing-period subscription usage snapshot for the authenticated user.
    [HttpGet("usage")]
    [Authorize]
    public async Task<IActionResult> GetUsageAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized("User id claim is missing.");
        }

        var usage = await _subscriptionUsageService.GetUsageAsync(userId, cancellationToken);
        return Ok(usage);
    }

    // Removes a reported filled/closed job from the shared job_search_cache. Idempotent: returns
    // 200 OK even if the job was already absent from the cache.
    [HttpPost("report-closed")]
    [Authorize]
    public async Task<IActionResult> ReportClosedAsync(
        [FromBody] ReportClosedJobRequestDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CompanyId) || string.IsNullOrWhiteSpace(request.JobUrl))
        {
            return BadRequest("companyId and jobUrl are required.");
        }

        var response = await _jobReportService.ReportClosedAsync(request, cancellationToken);
        return Ok(response);
    }

    // Streams job search results to the client using Server-Sent Events (SSE).
    // SSE is a long-lived, one-way HTTP connection (text/event-stream) that lets the server
    // push multiple events over time without the client re-polling or needing WebSockets.
    // The request timeout is extended (5 minutes) because the discovery/search process can
    // take a while and keeps the connection open for the duration of the stream.
    [HttpGet("search-stream")]
    [Authorize]
    [RequestTimeout(300000)]
    public async Task SearchStreamAsync(
        [FromQuery] string cities,
        [FromQuery] string jobTitle,
        [FromQuery] string skills,
        [FromQuery] int targetJobs = 30,
        [FromQuery] int maxCompanies = 50,
        [FromQuery] string? excludeCompanyIds = null)
    {
        var request = _jobSearchRequestService.ParseAndValidate(
            cities,
            jobTitle,
            skills,
            targetJobs,
            maxCompanies,
            excludeCompanyIds);

        if (!request.IsValid)
        {
            // Validation errors are returned as a normal HTTP 400 response, before the
            // response is switched over to an SSE stream.
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsync(request.ErrorMessage!);
            return;
        }

        // Cancel the stream if the client disconnects (e.g. closes the browser tab
        // or navigates away), so we stop doing unnecessary work server-side.
        var cancellationToken = HttpContext.RequestAborted;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            await Response.WriteAsync("User id claim is missing.");
            return;
        }

        // Required SSE response headers:
        // - Content-Type: text/event-stream tells the client this is an SSE stream.
        // - Cache-Control: no-cache prevents proxies/browsers from caching/buffering events.
        Response.Headers.Append("Content-Type", "text/event-stream");
        Response.Headers.Append("Cache-Control", "no-cache");

        // SSE requires each event to reach the client as soon as it's written, so response
        // buffering must be disabled; otherwise events would be held back and delivered late/batched.
        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        await foreach (var streamEvent in _jobSearchRequestService.SearchStreamAsync(
            userId,
            request,
            cancellationToken))
        {
            var json = JsonSerializer.Serialize(streamEvent, streamEvent.GetType(), SseJsonOptions);

            // SSE wire format: each event is a "data: <payload>" line followed by a blank line
            // ("\n\n") to mark the end of the event. Clients (e.g. EventSource) parse on this delimiter.
            await Response.WriteAsync($"data: {json}\n\n", cancellationToken);

            // Flush immediately so the event is sent over the wire right away instead of
            // waiting for the response stream to fill up or the action to complete.
            await Response.Body.FlushAsync(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}