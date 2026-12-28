using System.Text.Json;
using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Services.Interfaces;
using InterviewsOrganizer.Shared.Models;
using OpenAI.Chat;

namespace InterviewsOrganizer.Services;

public class JobExtractionAiService : IJobExtractionAiService
{
    private static readonly JsonSerializerOptions CaseInsensitiveOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly BinaryData ExtractionJsonSchema = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "jobs": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "url": { "type": "string" },
                  "title": { "type": "string" },
                  "location": { "type": "string" },
                  "summary": { "type": "string" },
                  "requirements": {
                    "type": "array",
                    "items": { "type": "string" }
                  },
                  "seniority": { "type": ["string", "null"] },
                  "fullDescription": { "type": ["string", "null"] },
                  "updatedDate": { "type": ["string", "null"] },
                  "workModel": { "type": ["string", "null"] }
                },
                "required": ["url", "title", "location", "summary", "requirements", "seniority", "fullDescription", "updatedDate", "workModel"],
                "additionalProperties": false
              }
            }
          },
          "required": ["jobs"],
          "additionalProperties": false
        }
        """);

    private readonly ChatClient _chatClient;
    private readonly ILogger<JobExtractionAiService> _logger;

    public JobExtractionAiService(ChatClient chatClient, ILogger<JobExtractionAiService> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public async Task<List<JobPostingDto>> ExtractAsync(
        CompanyDocument company,
        List<ParallelSearchResultDto> rawResults,
        string jobTitle,
        string skills,
        IReadOnlyCollection<string> cities,
        CancellationToken cancellationToken)
    {
        if (rawResults.Count == 0)
        {
            return [];
        }

        var citiesList = string.Join(", ", cities);
        var searchResultsJson = JsonSerializer.Serialize(rawResults);

        var prompt = $"""
            You are extracting real open job postings for one company.

            Company: {company.Name}
            Required job title: {jobTitle}
            Required skills: {skills}
            Allowed Israeli cities: {citiesList}

            Input search results JSON:
            {searchResultsJson}

            Instructions:
            1. Keep only jobs that are clearly open positions from the provided input text.
            2. Keep only jobs that genuinely match the requested job title and skills.
            3. Keep only jobs located in Israel and matching the allowed cities.
            4. Extract url, title, location, summary, requirements, and seniority strictly from the provided text.
            5. Zero hallucination: never invent URLs, requirements, location, or title.
            6. If no jobs match, return an empty jobs array.
            7. fullDescription: preserve ALL concrete details available from the excerpts (responsibilities,
               requirements, nice-to-haves, perks/benefits, work model) without summarizing them down
               to just a couple of sentences. If no richer detail than the summary is available, repeat
               the summary.
            8. updatedDate: extract the job posting/update date if explicitly present in the excerpt text
               or in the provided publish_date field, otherwise null. Do not guess.
            9. workModel: extract "Hybrid", "Remote", or "On-site" only if explicitly mentioned in the
               text, otherwise null. Do not infer.
            10. Reject and exclude any job whose excerpt indicates the position is filled, closed, expired,
                or no longer accepting applications. Treat phrases such as "Sorry, this position has been
                filled", "This position is no longer available", "Position closed", "No longer accepting
                applications", "This job posting has expired", "We are no longer hiring for this role", or
                similar wording as a strong signal to exclude that job entirely from the jobs array, even if
                it otherwise matches the title/skills/location criteria.
            """;

        var options = new ChatCompletionOptions
        {
            ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                jsonSchemaFormatName: "job_extraction",
                jsonSchema: ExtractionJsonSchema,
                jsonSchemaIsStrict: true)
        };

        ChatMessage[] messages =
        [
            new SystemChatMessage("You are a precise job data extractor."),
            new UserChatMessage(prompt)
        ];

        try
        {
            ChatCompletion completion = await _chatClient.CompleteChatAsync(messages, options, cancellationToken);
            var rawJson = completion.Content.Count > 0 ? completion.Content[0].Text : null;

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                _logger.LogWarning("Job extraction AI returned empty content for company {CompanyId} ({CompanyName}).", company.Id, company.Name);
                return [];
            }

            var response = JsonSerializer.Deserialize<JobExtractionAiResponse>(rawJson, CaseInsensitiveOptions);
            if (response is null || response.Jobs.Count == 0)
            {
                return [];
            }

            return response.Jobs
                .Where(job => !string.IsNullOrWhiteSpace(job.Url) && !string.IsNullOrWhiteSpace(job.Title))
                .Select(job =>
                {
                    var baseDto = new JobPostingDto(
                        CompanyId: company.Id,
                        CompanyName: company.Name,
                        CompanyLogoUrl: company.LogoUrl,
                        Title: job.Title,
                        Location: job.Location,
                        Url: job.Url,
                        Summary: job.Summary,
                        Requirements: job.Requirements ?? [],
                        Seniority: job.Seniority,
                        IsFromCache: false,
                        WorkModel: job.WorkModel,
                        FullDescription: job.FullDescription,
                        UpdatedDate: job.UpdatedDate);

                    return CompanyEnrichmentMapper.ApplyEnrichment(baseDto, company);
                })
                .ToList();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize AI job extraction result for company {CompanyId} ({CompanyName}).", company.Id, company.Name);
            return [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "AI job extraction failed for company {CompanyId} ({CompanyName}).", company.Id, company.Name);
            return [];
        }
    }

    private sealed record JobExtractionAiResponse(List<JobExtractionAiJob> Jobs);

    private sealed record JobExtractionAiJob(
        string Url,
        string Title,
        string Location,
        string Summary,
        List<string> Requirements,
        string? Seniority,
        string? FullDescription,
        string? UpdatedDate,
        string? WorkModel);
}