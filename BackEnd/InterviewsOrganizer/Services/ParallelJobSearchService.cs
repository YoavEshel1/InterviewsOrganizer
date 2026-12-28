using System.Text;
using System.Text.Json;
using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Services.Interfaces;
using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Services;

public class ParallelJobSearchService : IParallelJobSearchService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ParallelJobSearchService> _logger;

    public ParallelJobSearchService(HttpClient httpClient, ILogger<ParallelJobSearchService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<List<ParallelSearchResultDto>> SearchAsync(
        CompanyDocument company,
        string jobTitle,
        string skills,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(company.NormalizedDomain))
        {
            _logger.LogWarning("Skipping Parallel search for company {CompanyId} ({CompanyName}) because normalizedDomain is missing.", company.Id, company.Name);
            return [];
        }

        var searchQueries = new List<string>
        {
            $"{jobTitle} {skills} careers Israel".Trim(),
            $"{company.Name} {jobTitle} Israel".Trim()
        };

        var requestPayload = new
        {
            mode = "fast",
            search_queries = searchQueries,
            objective = $"Find open job positions at {company.Name} in Israel matching {jobTitle} and skills {skills}, including job title, location, and direct URL.",
            advanced_settings = new
            {
                source_policy = new
                {
                    include_domains = new[] { company.NormalizedDomain },
                    after_date = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd") // אופציונלי: רק משרות מהחודשיים האחרונים
                },
                fetch_policy = new
                {
                    max_age_seconds = 600 // get results from cache if they are not older than 10 minutes
                },
                max_results = 10
            }
        };

        var requestJson = JsonSerializer.Serialize(requestPayload);
        using var request = new HttpRequestMessage(HttpMethod.Post, "search")
        {
            Content = new StringContent(requestJson, Encoding.UTF8, "application/json")
        };

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Parallel search failed for company {CompanyId} ({CompanyName}). StatusCode: {StatusCode}. Response: {ResponseBody}",
                    company.Id,
                    company.Name,
                    (int)response.StatusCode,
                    responseBody);

                return [];
            }

            return ParseResults(responseBody, company.Id, company.Name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Parallel search threw an exception for company {CompanyId} ({CompanyName}).", company.Id, company.Name);
            return [];
        }
    }

    private List<ParallelSearchResultDto> ParseResults(string responseBody, string companyId, string companyName)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);

            if (!document.RootElement.TryGetProperty("results", out var resultsElement) || resultsElement.ValueKind != JsonValueKind.Array)
            {
                _logger.LogWarning("Parallel search returned a payload without a 'results' array for company {CompanyId} ({CompanyName}).", companyId, companyName);
                return [];
            }

            var results = new List<ParallelSearchResultDto>();
            foreach (var item in resultsElement.EnumerateArray())
            {
                var url = item.TryGetProperty("url", out var urlElement) ? urlElement.GetString() : null;
                var title = item.TryGetProperty("title", out var titleElement) ? titleElement.GetString() : null;

                if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }

                var excerpts = new List<string>();
                if (item.TryGetProperty("excerpts", out var excerptsElement))
                {
                    if (excerptsElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var excerpt in excerptsElement.EnumerateArray())
                        {
                            var text = excerpt.GetString();
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                excerpts.Add(text);
                            }
                        }
                    }
                    else if (excerptsElement.ValueKind == JsonValueKind.String)
                    {
                        var text = excerptsElement.GetString();
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            excerpts.Add(text);
                        }
                    }
                }

                var publishDate = item.TryGetProperty("publish_date", out var publishDateElement)
                    ? publishDateElement.GetString()
                    : null;

                results.Add(new ParallelSearchResultDto(url, title, excerpts, publishDate));
            }

            return results;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Parallel search response for company {CompanyId} ({CompanyName}).", companyId, companyName);
            return [];
        }
    }
}