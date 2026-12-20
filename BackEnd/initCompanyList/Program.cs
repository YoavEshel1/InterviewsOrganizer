using InitCompanyList.Pipeline;
using InitCompanyList.Services;
using Microsoft.Extensions.Configuration;

// ==========================================
// Configuration loading (User Secrets / environment variables)
// ==========================================
var inputDirectory = @"C:\Data\Code\FullStack\InterviewsOrganizer\tasks\sync_pages"; // Location of the source JSON files.
var checkpointFile = Path.Combine(inputDirectory, "_checkpoint.json");
var failedFile = Path.Combine(inputDirectory, "_failed_records.jsonl");
var skippedFile = Path.Combine(inputDirectory, "_skipped_inactive.jsonl");

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

var cosmosConnectionString = configuration["COSMOS_CONN"]
    ?? throw new InvalidOperationException("Missing 'COSMOS_CONN' in User Secrets.");
var blobConnectionString = configuration["BLOB_CONN"]
    ?? throw new InvalidOperationException("Missing 'BLOB_CONN' in User Secrets.");
var aoaiEndpoint = configuration["AOAI_ENDPOINT"]
    ?? throw new InvalidOperationException("Missing 'AOAI_ENDPOINT' in User Secrets.");
var aoaiKey = configuration["AOAI_KEY"]
    ?? throw new InvalidOperationException("Missing 'AOAI_KEY' in User Secrets.");
const string aoaiDeployment = "gpt-5.4-mini";

bool retryFailedMode = args.Contains("--retry-failed");
bool forceRefresh = args.Contains("--force-refresh");

// ==========================================
// Service initialization
// ==========================================
using var httpClient = WebsiteScraperService.CreateConfiguredHttpClient();

var scraperService = new WebsiteScraperService(httpClient);
var aiEnrichmentService = new CompanyAiEnrichmentService(aoaiEndpoint, aoaiKey, aoaiDeployment);
var storageService = await AzureStorageService.CreateAsync(cosmosConnectionString, blobConnectionString, httpClient);
var checkpointAndLogService = new CheckpointAndLogService(checkpointFile, failedFile, skippedFile);

var runner = new CompanyImportRunner(inputDirectory, scraperService, aiEnrichmentService, storageService, checkpointAndLogService);

// ==========================================
// Entry point
// ==========================================
await runner.RunAsync(retryFailedMode, forceRefresh);
