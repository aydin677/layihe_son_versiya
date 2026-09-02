namespace Eiphorus.Domain.Entities;

/// <summary>
/// Represents a passenger associated with a booking.
/// Stores complete passenger personal information, document details, and contact information.
/// </summary>
public class Passenger
{
    public int Id { get; set; }

    // ── Foreign Key ──────────────────────────────────────────
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    /// <summary>0-based passenger index matching seat selection order</summary>
    public int PassengerIndex { get; set; }

    // ── Personal Information ─────────────────────────────────
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }

    // ── Document Information ─────────────────────────────────
    /// <summary>Document type: "id_card", "passport", etc.</summary>
    public string? DocumentType { get; set; }

    /// <summary>Identity card subtype: "new" (FIN-based) or "old" (Serial-based). Only applicable for ID cards.</summary>
    public string? DocumentSubtype { get; set; }

    /// <summary>FIN code for Azerbaijan new generation identity cards</summary>
    public string? FinCode { get; set; }

    /// <summary>Serial number for Azerbaijan old generation identity cards</summary>
    public string? SerialNumber { get; set; }

    /// <summary>Document number for passports and other documents</summary>
    public string? DocumentNumber { get; set; }

    /// <summary>Document expiry date</summary>
    public DateOnly? DocumentExpiryDate { get; set; }

    // ── Contact Information ──────────────────────────────────
    /// <summary>Country calling code with + prefix (e.g. "+994")</summary>
    public string? PhoneCountryCode { get; set; }

    /// <summary>Phone operator prefix (e.g. "50")</summary>
    public string? PhonePrefix { get; set; }

    /// <summary>Phone number without country code or prefix</summary>
    public string? PhoneNumber { get; set; }

    // ── Passenger Status ─────────────────────────────────────
    /// <summary>Is this passenger a minor?</summary>
    public bool IsMinor { get; set; } = false;

    // ── Audit ────────────────────────────────────────────────
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
