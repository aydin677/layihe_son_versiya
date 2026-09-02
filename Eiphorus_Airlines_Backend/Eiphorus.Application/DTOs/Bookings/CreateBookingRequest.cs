namespace Eiphorus.Application.DTOs.Bookings;

/// <summary>
/// Checkout aşamasında rezervasyon oluşturma isteği DTO'su.
/// Frontend check_out.js'deki selectedBooking (localStorage) yapısından beslenir.
///
/// PassengerExtras: per-passenger extra assignments (new model).
/// The legacy single-ID fields (BaggageOptionId, MealOptionId, AssistanceOptionId)
/// are kept for backward compatibility but are ignored when PassengerExtras is present.
/// </summary>
public class CreateBookingRequest
{
    public int    FlightId      { get; set; }

    /// <summary>"Economy", "Premium Economy", "Business", "First"</summary>
    public string CabinClass    { get; set; } = string.Empty;

    /// <summary>"one-way" or "round-trip"</summary>
    public string TripType      { get; set; } = string.Empty;

    public int      PassengerCount { get; set; } = 1;
    public DateOnly DepartureDate  { get; set; }
    public DateOnly? ReturnDate    { get; set; }

    /// <summary>Selected seat code(s). Comma-separated when multiple. Null if not selected.</summary>
    public string? SelectedSeat     { get; set; }

    /// <summary>"Standard", "Window", "Aisle", "Middle", "ExtraLegroom"</summary>
    public string? SelectedSeatType { get; set; }

    /// <summary>
    /// Seat-type surcharge total (USD) calculated by the frontend seat-selection page.
    /// Stored on the booking so My Reservations can display the correct seat price.
    /// If 0 the seat has no surcharge.
    /// </summary>
    public decimal SeatExtraTotal { get; set; } = 0;

    // ── Per-passenger extras (new model) ─────────────────────────────
    /// <summary>
    /// Per-passenger extra selections. One entry per passenger (0-indexed).
    /// When this list is non-empty the legacy fields below are ignored.
    /// </summary>
    public List<PassengerExtrasRequest> PassengerExtras { get; set; } = new();

    /// <summary>
    /// Complete passenger information for all passengers.
    /// One entry per passenger (0-indexed).
    /// </summary>
    public List<PassengerInfoRequest> Passengers { get; set; } = new();

    // ── Legacy single-option fields (kept for backward compat) ────────
    /// <summary>Baggage ExtraOption ID for all passengers (legacy).</summary>
    public int? BaggageOptionId    { get; set; }

    /// <summary>Meal ExtraOption ID for all passengers (legacy).</summary>
    public int? MealOptionId       { get; set; }

    /// <summary>Assistance ExtraOption ID for all passengers (legacy).</summary>
    public int? AssistanceOptionId { get; set; }
}

/// <summary>
/// Extra selections for one passenger, identified by 0-based index.
/// </summary>
public class PassengerExtrasRequest
{
    /// <summary>0-based passenger index matching the seat selection order.</summary>
    public int PassengerIndex { get; set; }

    /// <summary>
    /// Baggage ExtraOption IDs selected for this passenger.
    /// Multiple values allowed (e.g. 20 kg + 32 kg bags).
    /// </summary>
    public List<int> BaggageOptionIds { get; set; } = new();

    /// <summary>
    /// Meal ExtraOption ID for this passenger.
    /// Null means no meal selected.
    /// Only one meal per passenger is allowed — validated by the service.
    /// </summary>
    public int? MealOptionId { get; set; }

    /// <summary>
    /// Assistance ExtraOption ID for this passenger.
    /// Null means no assistance selected.
    /// Only one assistance per passenger is allowed — validated by the service.
    /// </summary>
    public int? AssistanceOptionId { get; set; }
}

/// <summary>
/// Complete passenger personal, document, and contact information.
/// </summary>
public class PassengerInfoRequest
{
    /// <summary>0-based passenger index matching the seat selection order</summary>
    public int PassengerIndex { get; set; }

    // ── Personal Information ─────────────────────────────────
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }

    // ── Document Information ─────────────────────────────────
    /// <summary>Document type: "id_card", "passport", etc.</summary>
    public string? DocumentType { get; set; }

    /// <summary>Identity card subtype: "new" (FIN-based) or "old" (Serial-based)</summary>
    public string? DocumentSubtype { get; set; }

    /// <summary>FIN code for Azerbaijan new generation identity cards</summary>
    public string? FinCode { get; set; }

    /// <summary>Serial number for Azerbaijan old generation identity cards</summary>
    public string? SerialNumber { get; set; }

    /// <summary>Document number for passports and other documents</summary>
    public string? DocumentNumber { get; set; }

    /// <summary>Document expiry date</summary>
    public string? DocumentExpiryDate { get; set; }

    // ── Contact Information ──────────────────────────────────
    public string? PhoneCountryCode { get; set; }
    public string? PhonePrefix { get; set; }
    public string? PhoneNumber { get; set; }

    // ── Status ───────────────────────────────────────────────
    public bool IsMinor { get; set; } = false;
}

