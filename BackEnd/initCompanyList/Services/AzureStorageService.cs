using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InterviewsOrganizer.Shared.Models;
using Microsoft.Azure.Cosmos;

namespace InitCompanyList.Services;

/// <summary>
/// Handles persistence to Azure: upserting enriched company documents to Cosmos DB and uploading
/// raw company logo images to Blob Storage.
/// </summary>
public class AzureStorageService
{
    private readonly Container _companiesContainer;
    private readonly BlobContainerClient _logosContainer;
    private readonly HttpClient _httpClient;

    private AzureStorageService(Container companiesContainer, BlobContainerClient logosContainer, HttpClient httpClient)
    {
        _companiesContainer = companiesContainer;
        _logosContainer = logosContainer;
        _httpClient = httpClient;
    }

    /// <summary>
    /// Creates the Cosmos DB database/container and the Blob Storage logos container if they do
    /// not already exist, and returns a ready-to-use <see cref="AzureStorageService"/>.
    /// </summary>
    public static async Task<AzureStorageService> CreateAsync(
        string cosmosConnectionString,
        string blobConnectionString,
        HttpClient httpClient)
    {
        var cosmosClient = new CosmosClient(cosmosConnectionString, new CosmosClientOptions
        {
            AllowBulkExecution = true,
            SerializerOptions = new CosmosSerializationOptions { PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase }
        });
        var database = await cosmosClient.CreateDatabaseIfNotExistsAsync("InterviewsOrganizerDb");
        var container = (await database.Database.CreateContainerIfNotExistsAsync("companies", "/countryCode")).Container;

        var blobServiceClient = new BlobServiceClient(blobConnectionString);
        var logosContainer = blobServiceClient.GetBlobContainerClient("company-logos");
        await logosContainer.CreateIfNotExistsAsync(PublicAccessType.Blob);

        return new AzureStorageService(container, logosContainer, httpClient);
    }

    /// <summary>
    /// Upserts the enriched company document into the Cosmos DB <c>companies</c> container,
    /// partitioned by country code.
    /// </summary>
    public Task UpsertCompanyAsync(CompanyDocument document, CancellationToken ct) =>
        _companiesContainer.UpsertItemAsync(document, new PartitionKey(document.CountryCode), cancellationToken: ct);

    /// <summary>
    /// Queries a lightweight projection (id, normalizedDomain, normalizedName, lastUpdatedUtc) of
    /// every existing company document, used to build the in-memory idempotency lookup
    /// dictionaries at the start of an import run.
    /// </summary>
    public async Task<List<CompanyLookupProjection>> GetExistingCompanyLookupsAsync(CancellationToken ct)
    {
        var results = new List<CompanyLookupProjection>();

        var query = new QueryDefinition(
            "SELECT c.id, c.normalizedDomain, c.normalizedName, c.lastUpdatedUtc FROM c");

        using var iterator = _companiesContainer.GetItemQueryIterator<CompanyLookupProjection>(query);
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(ct);
            results.AddRange(response);
        }

        return results;
    }

    /// <summary>
    /// Downloads the raw logo image bytes (without resizing), detects the file extension from the
    /// response Content-Type, and uploads it to the <c>company-logos</c> public blob container as
    /// <c>il/{newId}.{ext}</c>. Returns the resulting blob URI, or <c>null</c> if the download fails.
    /// </summary>
    public async Task<string?> UploadLogoToBlobAsync(string? logoUrl, string newId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(logoUrl)) return null;

        try
        {
            using var response = await _httpClient.GetAsync(logoUrl, ct);
            if (!response.IsSuccessStatusCode) return null;

            var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/png";
            var extension = contentType switch
            {
                "image/jpeg" or "image/jpg" => ".jpg",
                "image/svg+xml" => ".svg",
                "image/webp" => ".webp",
                _ => ".png"
            };

            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length == 0) return null;

            var blobName = $"il/{newId}{extension}";
            var blobClient = _logosContainer.GetBlobClient(blobName);
            using var stream = new MemoryStream(bytes);
            await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = contentType }, cancellationToken: ct);

            return blobClient.Uri.ToString();
        }
        catch
        {
            // If the logo fails to upload, do not fail the whole company record — the UI will
            // simply fall back to showing a default avatar.
            return null;
        }
    }
}
