using InterviewsOrganizer.Data;
using InterviewsOrganizer.Models.Entities;
using InterviewsOrganizer.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InterviewsOrganizer.Repositories;

public class UserCompanySearchHistoryRepository : IUserCompanySearchHistoryRepository
{
    private readonly AppDbContext _context;

    public UserCompanySearchHistoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Dictionary<string, DateTime>> GetScannedMapAsync(
        string userId,
        string queryHash,
        CancellationToken cancellationToken)
    {
        return await _context.UserCompanySearchHistories
            .AsNoTracking()
            .Where(h => h.UserId == userId && h.QueryHash == queryHash)
            .ToDictionaryAsync(h => h.CompanyId, h => h.LastScannedUtc, StringComparer.Ordinal, cancellationToken);
    }

    public async Task UpsertScannedAsync(
        string userId,
        string queryHash,
        string companyId,
        DateTime scannedAtUtc,
        CancellationToken cancellationToken)
    {
        var existing = await _context.UserCompanySearchHistories
            .FirstOrDefaultAsync(
                h => h.UserId == userId && h.QueryHash == queryHash && h.CompanyId == companyId,
                cancellationToken);

        if (existing is not null)
        {
            existing.LastScannedUtc = scannedAtUtc;
        }
        else
        {
            _context.UserCompanySearchHistories.Add(new UserCompanySearchHistory
            {
                UserId = userId,
                QueryHash = queryHash,
                CompanyId = companyId,
                LastScannedUtc = scannedAtUtc
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
