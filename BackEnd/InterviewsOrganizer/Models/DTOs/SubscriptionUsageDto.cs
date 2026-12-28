namespace InterviewsOrganizer.Models.DTOs;

public record SubscriptionUsageDto(
    string PlanName,
    DateTime PeriodStartUtc,
    DateTime PeriodEndUtc,
    int CompaniesScanned,
    int CacheHits,
    int? MonthlyCompanyQuota,
    int? Remaining,
    bool IsQuotaExempt);
