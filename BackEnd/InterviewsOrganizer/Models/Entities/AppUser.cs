using Microsoft.AspNetCore.Identity;

namespace InterviewsOrganizer.Models.Entities
{
    public class AppUser : IdentityUser
    {
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiry { get; set; }

        /// <summary>
        /// Deterministic HMAC-SHA256 "blind index" of the normalized email address.
        /// Used for all equality lookups since Email/NormalizedEmail are encrypted at rest.
        /// </summary>
        public string EmailHash { get; set; } = string.Empty;

        /// <summary>
        /// Timestamp when this row's Email/NormalizedEmail were last encrypted. Null means the row
        /// still holds legacy plaintext and is pending migration by EmailEncryptionMigrator.
        /// </summary>
        public DateTime? EmailEncryptedAt { get; set; }

        // Billing-ready fields. These are intentionally nullable/decoupled from any payment
        // provider SDK: a future POST /api/billing/webhook handler will update PlanName,
        // SubscriptionStartUtc, SubscriptionEndUtc, and MonthlyCompanyQuota when a subscription
        // is created/changed/cancelled, without requiring any change to the scan/quota logic.

        /// <summary>
        /// Subscription plan name. Conceptually defaults to "Free" when null.
        /// </summary>
        public string? PlanName { get; set; }

        /// <summary>
        /// Start of the current paid subscription period, if any. When null (together with
        /// <see cref="SubscriptionEndUtc"/>), the current UTC calendar month is used instead.
        /// </summary>
        public DateTime? SubscriptionStartUtc { get; set; }

        /// <summary>
        /// End of the current paid subscription period, if any.
        /// </summary>
        public DateTime? SubscriptionEndUtc { get; set; }

        /// <summary>
        /// Monthly company-scan quota. Conceptually defaults to 30 for the Free tier when null.
        /// </summary>
        public int? MonthlyCompanyQuota { get; set; }

        /// <summary>
        /// When true, this user bypasses quota blocking/capping entirely (e.g. test/admin users),
        /// while usage is still tracked for measurement purposes.
        /// </summary>
        public bool IsQuotaExempt { get; set; }
    }
}