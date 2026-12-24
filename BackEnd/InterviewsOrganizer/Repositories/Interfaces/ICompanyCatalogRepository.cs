using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Repositories.Interfaces;

public interface ICompanyCatalogRepository
{
    Task<IReadOnlyList<CompanyDocument>> GetCandidatesByCitiesAsync(
        IReadOnlyCollection<string> cities,
        IReadOnlyCollection<string> excludeCompanyIds,
        int offset,
        int limit,
        CancellationToken cancellationToken);

    Task UpdateLastSearchedUtcAsync(
        string companyId,
        string countryCode,
        DateTime searchedAtUtc,
        CancellationToken cancellationToken);
}