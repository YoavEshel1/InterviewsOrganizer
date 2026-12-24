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

    private static string BuildCacheId(string companyId, string queryHash) => $"{companyId}_{queryHash}";
}