using InterviewsOrganizer.Repositories.Interfaces;
using InterviewsOrganizer.Shared.Models;
using Microsoft.Azure.Cosmos;

namespace InterviewsOrganizer.Repositories;

public class CompanyCatalogRepository : ICompanyCatalogRepository
{
    private const string DatabaseName = "InterviewsOrganizerDb";
    private const string CompaniesContainerName = "companies";

    private readonly Container _companiesContainer;

    public CompanyCatalogRepository(CosmosClient cosmosClient)
    {
        _companiesContainer = cosmosClient.GetContainer(DatabaseName, CompaniesContainerName);
    }

    public async Task<IReadOnlyList<CompanyDocument>> GetCandidatesByCitiesAsync(
        IReadOnlyCollection<string> cities,
        IReadOnlyCollection<string> excludeCompanyIds,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        if (cities.Count == 0 || limit <= 0)
        {
            return [];
        }

        var normalizedCities = cities
            .Where(city => !string.IsNullOrWhiteSpace(city))
            .Select(city => city.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (normalizedCities.Count == 0)
        {
            return [];
        }

        var query = new QueryDefinition(
            "SELECT * FROM c WHERE EXISTS (SELECT VALUE l FROM l IN c.locations WHERE ARRAY_CONTAINS(@cities, LOWER(l.city)))")
            .WithParameter("@cities", normalizedCities);

        var results = new List<CompanyDocument>();
        using var iterator = _companiesContainer.GetItemQueryIterator<CompanyDocument>(query);

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);
            results.AddRange(response);
        }

        var excludedIds = excludeCompanyIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return results
            .Where(company => !excludedIds.Contains(company.Id))
            .OrderBy(company => company.LastSearchedUtc ?? DateTime.MinValue)
            .ThenBy(company => company.Id, StringComparer.Ordinal)
            .Skip(offset)
            .Take(limit)
            .ToList();
    }

    public async Task UpdateLastSearchedUtcAsync(
        string companyId,
        string countryCode,
        DateTime searchedAtUtc,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<PatchOperation> operations =
        [
            PatchOperation.Set("/lastSearchedUtc", searchedAtUtc)
        ];

        await _companiesContainer.PatchItemAsync<CompanyDocument>(
            id: companyId,
            partitionKey: new PartitionKey(countryCode),
            patchOperations: operations,
            cancellationToken: cancellationToken);
    }
}