namespace Eiphorus.Domain.Entities;

/// <summary>
/// Stores system-wide configuration settings for the airline.
/// Only one row should exist in the database.
/// Includes cancellation/refund rules, default language, currency, and timezone.
/// </summary>
public class SystemSettings
{
    public int Id { get; set; }

    // ── Reservation Cancellation/Refund Rules ────────────────────────
    /// <summary>Refund percentage for cancellations more than 7 days before flight (0-100)</summary>
    public int RefundOver7Days { get; set; } = 100;

    /// <summary>Refund percentage for cancellations 24 hours to 7 days before flight (0-100)</summary>
    public int Refund24hTo7d { get; set; } = 80;

    /// <summary>Refund percentage for cancellations 3 to 24 hours before flight (0-100)</summary>
    public int Refund3hTo24h { get; set; } = 50;

    /// <summary>Allow cancellations less than 3 hours before departure</summary>
    public bool AllowCancellationUnder3h { get; set; } = false;

    /// <summary>Allow cancellations after online check-in</summary>
    public bool AllowCancellationAfterCheckin { get; set; } = false;

    // ── System Defaults ───────────────────────────────────────────────
    /// <summary>Default language code (az, en, ru)</summary>
    public string DefaultLanguage { get; set; } = "en";

    /// <summary>Default currency code (USD, EUR, AZN)</summary>
    public string DefaultCurrency { get; set; } = "USD";

    /// <summary>Default timezone (IANA format, e.g., "Asia/Baku", "UTC")</summary>
    public string DefaultTimezone { get; set; } = "UTC";

    // ── Metadata ──────────────────────────────────────────────────────
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
