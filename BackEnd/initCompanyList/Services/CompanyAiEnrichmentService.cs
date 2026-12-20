using System.ClientModel;
using System.Text.Json;
using Azure.AI.OpenAI;
using InitCompanyList.Models;
using OpenAI.Chat;

namespace InitCompanyList.Services;

/// <summary>
/// Wraps the Azure OpenAI (<c>gpt-4o-mini</c>) chat client and enforces a strict JSON Schema via
/// Structured Outputs so every enrichment response is guaranteed to deserialize into
/// <see cref="AiCompanyEnrichment"/>.
/// </summary>
public class CompanyAiEnrichmentService
{
    private const int MaxRateLimitRetries = 2;

    private static readonly JsonSerializerOptions EnrichmentDeserializationOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ChatClient _chatClient;

    private static readonly BinaryData EnrichmentJsonSchema = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "isActive": { "type": "boolean" },
            "description": {
              "type": "string",
              "description": "A 3-4 sentence, factual, candidate-oriented summary covering the company's core product/customers and business model, its scale/maturity/stability, and its main technological domains."
            },
            "updatedWebsite": { "type": ["string", "null"] },
            "sector": { "type": "string" },
            "stage": { "type": ["string", "null"] },
            "employeesRange": { "type": ["string", "null"] },
            "foundedYear": { "type": ["integer", "null"] },
            "raisedUsd": { "type": ["integer", "null"] },
            "acquiredBy": { "type": ["string", "null"] },
            "israeliCities": { "type": "array", "items": { "type": "string" } },
            "address": {
              "type": "array",
              "items": { "type": "string" },
              "description": "All known physical office/R&D addresses of the company in Israel, preferring the exact street address with house number when known, falling back to the complex/building name when the exact address is unknown, and omitting the entry entirely when neither is known. Return an empty array if no Israeli presence is known. Do not fabricate street names, house numbers, or complex names."
            }
          },
          "required": ["isActive", "description", "updatedWebsite", "sector", "stage", "employeesRange", "foundedYear", "raisedUsd", "acquiredBy", "israeliCities", "address"],
          "additionalProperties": false
        }
        """);

    public CompanyAiEnrichmentService(string endpoint, string apiKey, string deploymentName)
    {
        var client = new AzureOpenAIClient(new Uri(endpoint), new ApiKeyCredential(apiKey));
        _chatClient = client.GetChatClient(deploymentName);
    }

    /// <summary>
    /// Enriches a raw company record using the AI's own knowledge of the company and web search
    /// (rather than scraped HTML), returning a structured, schema-validated AI result. Automatically
    /// retries up to <see cref="MaxRateLimitRetries"/> times with exponential backoff when
    /// Azure OpenAI returns HTTP 429 (rate_limit_exceeded).
    /// </summary>
    public async Task<AiCompanyEnrichment> EnrichAsync(SncCompanyRaw raw, WebsiteCheckResult site, IEnumerable<string> allowedCities, CancellationToken ct)
    {
        var cityListStr = string.Join(", ", allowedCities);
        var prompt = $"""
            Analyze this Israeli high-tech company and return structured JSON.
            Existing Data:
            - Name: {raw.Name}
            - Oneliner: {raw.Oneliner}
            - Website (after redirects, confirmed reachable): {site.FinalUrl}
            - Sector: {raw.PrimarySector}
            - Stage: {raw.Stage}
            - Employees: {raw.Employees}
            - FoundedYear: {raw.FoundedYear}
            - RaisedUSD: {raw.Raised}

            The website above returned a successful HTTP response (not an error), so the company's
            website is confirmed to be online and reachable. Use your own knowledge of this company
            (including recent news, acquisitions, or shutdowns) to determine its current status and
            fill in the fields below.

            Rules:
            1. isActive: Default to true. Set isActive = false ONLY if you have clear knowledge that
               the company permanently shut down / ceased operations entirely. A reachable website is
               strong evidence the company is active; do not mark it inactive merely due to lack of
               information. If acquired, isActive = true, stage = "Acquired", set acquiredBy, and set
               updatedWebsite to the parent/product URL.
            2. description: Write 3-4 clear, factual sentences aimed at a software engineer evaluating
               this company as a potential employer. Cover the following, in order:
               a. Core Product & Customers: what the company actually builds/sells, its business model
                  (e.g., B2B SaaS, Enterprise, B2C), and its target customers.
               b. Scale, Maturity & Stability: whether it is an early-stage startup, growth-stage
                  company, established private company, publicly traded corporation, or a local R&D
                  center of a multinational company, along with an approximate sense of its
                  global/Israeli footprint and stability.
               c. Tech Domain & Engineering Focus: the main technological domains it operates in (e.g.,
                  cybersecurity, cloud infrastructure, AI/data, fintech, health-tech).
               Anti-hallucination rule: base this strictly on the provided JSON metadata and
               well-established factual knowledge of the company; do not invent exact headcount
               numbers, recent funding rounds, or other unverified claims. If the company is small or
               not well-known, keep the description concise and grounded strictly in the provided
               metadata rather than guessing.
            3. israeliCities: Identify the company's Israeli headquarters and/or R&D office locations
               using your own knowledge of this company plus the metadata above. Map each known or
               reasonably inferred office location to the closest matching city from this list
               (choose the nearest major city if the real location is a suburb or nearby town, e.g. a
               company based in Yokneam Illit should map to "Yokneam"): [{cityListStr}]. Only return
               an empty array if you have no knowledge of this company having any presence in Israel
               at all. Do not return an empty array merely because you are unsure of the exact city;
               in that case, make your best-effort guess based on the company's sector, funding
               stage, and any other clues (most Israeli tech startups are based in or near Tel Aviv).
            4. address: Do not rely on scraping HTML pages for addresses; rely solely on the metadata
               above combined with your own factual knowledge. Find all known physical addresses of
               the company's offices/R&D centers in Israel and return them as an array of strings.
               Prefer, in order of preference:
               a. The exact street address including street name and house/building number (e.g.
                  "HaArba'a St 28, Tel Aviv", "Derech Menachem Begin 132, Tel Aviv"), if you know it
                  with confidence.
               b. If the exact street/house number is not known, the name of the office park,
                  business complex, or building/tower where the company is located (e.g. "Azrieli
                  Sarona Tower, Tel Aviv", "Matam Park, Haifa"), if known.
               c. If neither of the above is known with confidence, leave that entry blank (do not
                  include a city-only guess, and do not fabricate street names, house numbers, or
                  complex names).
               If the company has multiple branches in Israel, collect all known addresses/complexes
               into the array (omitting entries you cannot determine per rule c). If no Israeli
               presence is known at all, return an empty array []. Keep this array consistent with
               israeliCities: every city referenced in address should also be represented (via its
               closest matching city) in israeliCities, and vice versa.
            5. employeesRange: Normalize to one of: "1-10", "11-50", "51-200", "201-500", "500+".
            """;

        var options = new ChatCompletionOptions
        {
            // gpt-5.4-mini only supports default sampling options; no custom Temperature or
            // ReasoningEffortLevel is set here (the latter is also unsupported by the currently
            // installed Azure.AI.OpenAI SDK version).
            ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                jsonSchemaFormatName: "company_enrichment",
                jsonSchema: EnrichmentJsonSchema,
                jsonSchemaIsStrict: true)
        };

        ChatMessage[] messages =
        [
            new SystemChatMessage("You are a precise tech company data analyst."),
            new UserChatMessage(prompt)
        ];

        ChatCompletion completion = await CompleteChatWithRetryAsync(messages, options, ct);

        var rawJson = completion.Content.Count > 0 ? completion.Content[0].Text : null;

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            LogAiError(raw.Name, null, "AI response content was empty (possible content filter or refusal).");
            throw new InvalidOperationException($"Empty AI response content for '{raw.Name}'.");
        }

        try
        {
            var result = JsonSerializer.Deserialize<AiCompanyEnrichment>(rawJson, EnrichmentDeserializationOptions);
            if (result is null)
            {
                LogAiError(raw.Name, null, $"AI response deserialized to null. Raw JSON: {rawJson}");
                throw new InvalidOperationException($"AI response deserialized to null for '{raw.Name}'.");
            }

            return result;
        }
        catch (JsonException ex)
        {
            LogAiError(raw.Name, null, $"Failed to parse AI JSON response: {ex.Message}. Raw JSON: {rawJson}");
            throw;
        }
    }

    /// <summary>
    /// Calls the chat completion endpoint, retrying up to <see cref="MaxRateLimitRetries"/> times
    /// with exponential backoff when Azure OpenAI responds with HTTP 429 (rate_limit_exceeded).
    /// Honors the server-provided Retry-After header when present; otherwise falls back to an
    /// increasing delay. After the retries are exhausted the exception propagates so the caller
    /// logs it as a failed record.
    /// </summary>
    private async Task<ChatCompletion> CompleteChatWithRetryAsync(ChatMessage[] messages, ChatCompletionOptions options, CancellationToken ct)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return await _chatClient.CompleteChatAsync(messages, options, ct);
            }
            catch (ClientResultException ex) when (ex.Status == 429 && attempt < MaxRateLimitRetries)
            {
                var delay = GetRetryDelay(ex, attempt);
                Console.WriteLine($"[RATE_LIMIT] Waiting {delay.TotalSeconds:F0}s before retry {attempt + 1}/{MaxRateLimitRetries}...");
                await Task.Delay(delay, ct);
            }
            catch (ClientResultException ex)
            {
                LogAiError(null, ex.Status, ex.Message);
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogAiError(null, null, ex.Message);
                throw;
            }
        }
    }

    /// <summary>
    /// Writes an AI enrichment failure to the console in red so that silent fallbacks to raw
    /// metadata (e.g. the SNC oneliner, empty locations/address) never hide the underlying
    /// Azure OpenAI HTTP status code or error message.
    /// </summary>
    private static void LogAiError(string? companyName, int? httpStatusCode, string errorMessage)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        var prefix = companyName is null ? "[AI_ERROR]" : $"[AI_ERROR] '{companyName}':";
        var statusPart = httpStatusCode is not null ? $" HTTP {httpStatusCode} -" : string.Empty;
        Console.WriteLine($"{prefix}{statusPart} {errorMessage}");
        Console.ResetColor();
    }

    /// <summary>
    /// Extracts the server-suggested Retry-After duration from a 429 response if available,
    /// otherwise returns an exponentially increasing fallback delay.
    /// </summary>
    private static TimeSpan GetRetryDelay(ClientResultException ex, int attempt)
    {
        if (ex.GetRawResponse()?.Headers.TryGetValue("Retry-After", out var retryAfterValue) == true
            && double.TryParse(retryAfterValue, out var retryAfterSeconds))
        {
            return TimeSpan.FromSeconds(retryAfterSeconds);
        }

        // Exponential backoff fallback: 5s, 10s.
        return TimeSpan.FromSeconds(5 * Math.Pow(2, attempt));
    }
}
