using System.Net;
using System.Web;
using InitCompanyList.Models;

namespace InitCompanyList.Services;

/// <summary>
/// Cleans/normalizes incoming company website URLs and checks reachability (following
/// redirects). Content scraping is intentionally not performed; company status/enrichment is
/// determined entirely by the AI's own knowledge in <see cref="CompanyAiEnrichmentService"/>.
/// </summary>
public class WebsiteScraperService
{
    private readonly HttpClient _httpClient;

    public WebsiteScraperService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Creates an <see cref="HttpClient"/> preconfigured for website reachability checks: follows
    /// redirects, decompresses responses, uses a browser-like User-Agent, and applies a short
    /// timeout so a single unresponsive site cannot stall the whole pipeline.
    /// </summary>
    public static HttpClient CreateConfiguredHttpClient()
    {
        var httpClient = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            AutomaticDecompression = DecompressionMethods.All
        })
        {
            Timeout = TimeSpan.FromSeconds(8)
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36");
        return httpClient;
    }

    /// <summary>
    /// Cleans tracking/bot-protection redirect URLs (e.g. validate.perfdrive.com) by extracting the
    /// real destination from the <c>ssc</c> query parameter, and ensures the URL has an HTTP(S) scheme.
    /// </summary>
    public string? CleanIncomingUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        if (url.Contains("validate.perfdrive.com", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(url);
            var ssc = HttpUtility.ParseQueryString(uri.Query)["ssc"];
            if (!string.IsNullOrWhiteSpace(ssc)) return ssc;
        }

        return url.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? url : $"https://{url}";
    }

    /// <summary>
    /// Checks whether the website is reachable, following redirects automatically. Any response
    /// that is not a client/server error (i.e. status code below 400, or a 403 which commonly
    /// indicates bot-protection rather than an actually dead site) is treated as "alive". No HTML
    /// content is parsed or returned; the AI enrichment step relies entirely on its own knowledge
    /// to judge company status and details.
    /// </summary>
    public async Task<WebsiteCheckResult> CheckWebsiteAndExtractSnippetAsync(string? url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url)) return new WebsiteCheckResult(false, null);

        try
        {
            using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);

            bool isAlive = (int)response.StatusCode < 400 || response.StatusCode == HttpStatusCode.Forbidden;
            if (!isAlive) return new WebsiteCheckResult(false, null);

            var finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url;
            return new WebsiteCheckResult(true, finalUrl);
        }
        catch
        {
            return new WebsiteCheckResult(false, null);
        }
    }
}

