using InterviewsOrganizer.Data;
using InterviewsOrganizer.Models.DTOs;
using InterviewsOrganizer.Models.Entities;
using InterviewsOrganizer.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InterviewsOrganizer.Services;

/// <summary>
/// Resolves the active billing period for a user, tracks monthly company-scan usage in SQL
/// Server, and enforces the monthly quota (unless the user is quota-exempt).
///
/// Billing webhook note: a future POST /api/billing/webhook handler is expected to update
/// AppUser.PlanName, AppUser.SubscriptionStartUtc, AppUser.SubscriptionEndUtc, and
/// AppUser.MonthlyCompanyQuota when a subscription is created/renewed/cancelled. This service
/// only reads those fields, so no changes here are required when billing integration is added.
/// </summary>
public class SubscriptionUsageService : ISubscriptionUsageService
{
    private const string DefaultPlanName = "Free";
    private const int DefaultMonthlyCompanyQuota = 30;

    private readonly AppDbContext _context;

    public SubscriptionUsageService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SubscriptionUsageDto> GetUsageAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        var (periodStartUtc, periodEndUtc) = ResolvePeriod(user);
        var usage = await GetOrCreateUsageAsync(userId, periodStartUtc, periodEndUtc, cancellationToken, trackChanges: false);

        var monthlyCompanyQuota = user.IsQuotaExempt ? (int?)null : (user.MonthlyCompanyQuota ?? DefaultMonthlyCompanyQuota);
        var remaining = monthlyCompanyQuota is null
            ? (int?)null
            : Math.Max(0, monthlyCompanyQuota.Value - usage.CompaniesScanned);

        return new SubscriptionUsageDto(
            PlanName: user.PlanName ?? DefaultPlanName,
            PeriodStartUtc: periodStartUtc,
            PeriodEndUtc: periodEndUtc,
            CompaniesScanned: usage.CompaniesScanned,
            CacheHits: usage.CacheHits,
            MonthlyCompanyQuota: monthlyCompanyQuota,
            Remaining: remaining,
            IsQuotaExempt: user.IsQuotaExempt);
    }

    public async Task<int?> GetRemainingQuotaAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        if (user.IsQuotaExempt)
        {
            return null;
        }

        var (periodStartUtc, periodEndUtc) = ResolvePeriod(user);
        var usage = await GetOrCreateUsageAsync(userId, periodStartUtc, periodEndUtc, cancellationToken, trackChanges: false);

        var monthlyCompanyQuota = user.MonthlyCompanyQuota ?? DefaultMonthlyCompanyQuota;
        return Math.Max(0, monthlyCompanyQuota - usage.CompaniesScanned);
    }

    public async Task IncrementUsageAsync(string userId, bool isFromCache, CancellationToken cancellationToken)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        var (periodStartUtc, periodEndUtc) = ResolvePeriod(user);
        var usage = await GetOrCreateUsageAsync(userId, periodStartUtc, periodEndUtc, cancellationToken, trackChanges: true);

        // Always increment CompaniesScanned, even for quota-exempt users, so real usage remains
        // measurable for reporting/cost purposes.
        usage.CompaniesScanned++;
        if (isFromCache)
        {
            usage.CacheHits++;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<AppUser> GetUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            throw new InvalidOperationException($"User '{userId}' was not found.");
        }

        return user;
    }

    private async Task<UserSubscriptionUsage> GetOrCreateUsageAsync(
        string userId,
        DateTime periodStartUtc,
        DateTime periodEndUtc,
        CancellationToken cancellationToken,
        bool trackChanges)
    {
        var query = _context.UserSubscriptionUsages.AsQueryable();
        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        var existing = await query.FirstOrDefaultAsync(
            u => u.UserId == userId && u.PeriodStartUtc == periodStartUtc && u.PeriodEndUtc == periodEndUtc,
            cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        if (!trackChanges)
        {
            // Read-only callers (usage snapshot/remaining-quota checks) should not create rows;
            // return a transient zeroed instance instead.
            return new UserSubscriptionUsage
            {
                UserId = userId,
                PeriodStartUtc = periodStartUtc,
                PeriodEndUtc = periodEndUtc,
                CompaniesScanned = 0,
                CacheHits = 0
            };
        }

        var created = new UserSubscriptionUsage
        {
            UserId = userId,
            PeriodStartUtc = periodStartUtc,
            PeriodEndUtc = periodEndUtc,
            CompaniesScanned = 0,
            CacheHits = 0
        };

        _context.UserSubscriptionUsages.Add(created);
        return created;
    }

    private static (DateTime PeriodStartUtc, DateTime PeriodEndUtc) ResolvePeriod(AppUser user)
    {
        if (user.SubscriptionStartUtc.HasValue && user.SubscriptionEndUtc.HasValue)
        {
            return (user.SubscriptionStartUtc.Value, user.SubscriptionEndUtc.Value);
        }

        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);
        return (start, end);
    }
}
