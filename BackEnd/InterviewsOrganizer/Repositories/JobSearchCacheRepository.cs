using InterviewsOrganizer.Repositories.Interfaces;
using InterviewsOrganizer.Shared.Models;
using Microsoft.Azure.Cosmos;

namespace InterviewsOrganizer.Repositories;

public class JobSearchCacheRepository : IJobSearchCacheRepository
{
    private const string DatabaseName = "InterviewsOrganizerDb";
    private const string CacheContainerName = "job_search_cache";

    private readonly Lazy<Task<Container>> _cacheContainerFactory;

    public JobSearchCacheRepository(CosmosClient cosmosClient)
    {
        _cacheContainerFactory = new Lazy<Task<Container>>(async () =>
        {
            var database = await cosmosClient.CreateDatabaseIfNotExistsAsync(DatabaseName);
            var containerProperties = new ContainerProperties(CacheContainerName, "/queryHash")
            {
                DefaultTimeToLive = -1
            };
            var container = await database.Database.CreateContainerIfNotExistsAsync(containerProperties);
            return container.Container;
        });
    }

    public async Task<JobSearchCacheDocument?> GetAsync(
        string companyId,
        string queryHash,
        CancellationToken cancellationToken)
    {
        var container = await _cacheContainerFactory.Value;
        var cacheId = BuildCacheId(companyId, queryHash);

        try
        {
            var response = await container.ReadItemAsync<JobSearchCacheDocument>(
                id: cacheId,
                partitionKey: new PartitionKey(queryHash),
                cancellationToken: cancellationToken);

            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task UpsertAsync(JobSearchCacheDocument document, CancellationToken cancellationToken)
    {
        var container = await _cacheContainerFactory.Value;
        await container.UpsertItemAsync(document, new PartitionKey(document.QueryHash), cancellationToken: cancellationToken);
    }

    public async Task<int> RemoveJobAsync(
        string companyId,
        string jobUrl,
        string? queryHash,
        CancellationToken cancellationToken)
    {
        var container = await _cacheContainerFactory.Value;
        var normalizedJobUrl = jobUrl.Trim();

        if (!string.IsNullOrWhiteSpace(queryHash))
        {
            // Fast path: the caller knows the queryHash, so we can do a single-partition point
            // read/update instead of a cross-partition query.
            var document = await GetAsync(companyId, queryHash, cancellationToken);
            if (document is null)
            {
                return 0;
            }

            return await RemoveJobFromDocumentAsync(container, document, normalizedJobUrl, cancellationToken);
        }

        // No queryHash supplied: find every cached document for this company across all
        // queryHash partitions via a cross-partition query.
        var queryDefinition = new QueryDefinition("SELECT * FROM c WHERE c.companyId = @companyId")
            .WithParameter("@companyId", companyId);

        var removedCount = 0;
        using var iterator = container.GetItemQueryIterator<JobSearchCacheDocument>(queryDefinition);
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);
            foreach (var document in response)
            {
                removedCount += await RemoveJobFromDocumentAsync(container, document, normalizedJobUrl, cancellationToken);
            }
        }

        return removedCount;
    }

    private static async Task<int> RemoveJobFromDocumentAsync(
        Container container,
        JobSearchCacheDocument document,
        string normalizedJobUrl,
        CancellationToken cancellationToken)
    {
        var remainingJobs = document.Jobs
            .Where(job => !string.Equals(job.Url?.Trim(), normalizedJobUrl, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var removedCount = document.Jobs.Count - remainingJobs.Count;
        if (removedCount == 0)
        {
            return 0;
        }

        var updatedDocument = document with { Jobs = remainingJobs };
        await container.UpsertItemAsync(
            updatedDocument,
            new PartitionKey(updatedDocument.QueryHash),
            cancellationToken: cancellationToken);

        return removedCount;
    }

    private static string BuildCacheId(string companyId, string queryHash) => $"{companyId}_{queryHash}";
}