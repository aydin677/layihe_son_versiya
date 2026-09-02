namespace Eiphorus.Application.DTOs.Bookings;

/// <summary>
/// Booking response DTO returned to the frontend after creation or retrieval.
/// Includes the per-passenger extras breakdown as well as the aggregated price total.
/// The legacy single-extra fields (Baggage, Meal, Assistance) are retained for
/// backward-compatible rendering in check_out.js.
/// </summary>
public class BookingResponse
{
    public int    Id               { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public string Status           { get; set; } = string.Empty;

    // Flight ID (null if flight was hard-deleted)
    public int? FlightId { get; set; }

    // Flight Status
    public string FlightStatus     { get; set; } = string.Empty;

    // Deliberately independent from reservation Status.
    public string CheckInStatus    { get; set; } = "NotCompleted";

    // Passenger
    public string PassengerFullName { get; set; } = string.Empty;
    public int    PassengerCount    { get; set; }

    // Flight
    public string  Airline       { get; set; } = string.Empty;
    public string  FlightNumber  { get; set; } = string.Empty;
    public string  From          { get; set; } = string.Empty;
    public string  To            { get; set; } = string.Empty;
    public string  Aircraft      { get; set; } = string.Empty;
    public string  CabinClass    { get; set; } = string.Empty;
    public string  TripType      { get; set; } = string.Empty;
    public string  DepartureDate { get; set; } = string.Empty;
    public string? ReturnDate    { get; set; }

    // ── Outbound schedule (times as "HH:mm" strings) ──────────────────
    public string? DepartureTime    { get; set; }
    /// <summary>Outbound departure as an exact UTC instant for time-based UI rules.</summary>
    public DateTime? DepartureUtc   { get; set; }
    public string? ArrivalTime      { get; set; }
    /// <summary>Arrival date as "yyyy-MM-dd". May differ from DepartureDate when the
    /// flight crosses midnight.</summary>
    public string? ArrivalDate      { get; set; }
    public int     DurationMinutes  { get; set; }
    public int     Stops            { get; set; }

    // ── Timezone IDs for outbound (IANA strings, e.g. "Asia/Baku") ──
    public string? DepartureTimeZoneId { get; set; }
    public string? ArrivalTimeZoneId   { get; set; }

    // ── Localized city names (language-aware From/To) ────────────────
    /// <summary>Departure city name in the user's language (Az/En/Ru).</summary>
    public string? FromAz { get; set; }
    public string? FromEn { get; set; }
    public string? FromRu { get; set; }
    /// <summary>Arrival city name in the user's language (Az/En/Ru).</summary>
    public string? ToAz   { get; set; }
    public string? ToEn   { get; set; }
    public string? ToRu   { get; set; }

    // ── Return-leg schedule (round-trip only) ────────────────────────
    public string? ReturnDepartureTime   { get; set; }
    public string? ReturnArrivalTime     { get; set; }
    public string? ReturnArrivalDate     { get; set; }
    public int?    ReturnDurationMinutes { get; set; }
    /// <summary>Return-leg departure airport IATA code (e.g. "IST").</summary>
    public string? ReturnFrom            { get; set; }
    /// <summary>Return-leg arrival airport IATA code (e.g. "GYD").</summary>
    public string? ReturnTo              { get; set; }

    // ── Timezone IDs for return leg ──────────────────────────────────
    public string? ReturnDepartureTimeZoneId { get; set; }
    public string? ReturnArrivalTimeZoneId   { get; set; }

    // ── Localized return-leg city names ──────────────────────────────
    public string? ReturnFromAz { get; set; }
    public string? ReturnFromEn { get; set; }
    public string? ReturnFromRu { get; set; }
    public string? ReturnToAz   { get; set; }
    public string? ReturnToEn   { get; set; }
    public string? ReturnToRu   { get; set; }

    // Seat
    public string? SelectedSeat     { get; set; }
    public string? SelectedSeatType { get; set; }

    // ── Per-passenger extras (new model) ─────────────────────────────
    /// <summary>
    /// Full per-passenger extra breakdown. Used by my-bookings / detail views.
    /// </summary>
    public List<PassengerExtrasResponse> PassengerExtras { get; set; } = new();

    // ── Legacy aggregated extras (backward compat with check_out.js) ─
    /// <summary>First baggage selection across all passengers (or null).</summary>
    public BookingExtraDto? Baggage    { get; set; }

    /// <summary>First meal selection across all passengers (or null).</summary>
    public BookingExtraDto? Meal       { get; set; }

    /// <summary>First assistance selection across all passengers (or null).</summary>
    public BookingExtraDto? Assistance { get; set; }

    // Prices (all USD)
    public decimal TicketPrice    { get; set; }
    /// <summary>Seat-type surcharge total (USD). 0 when no seat surcharge.</summary>
    public decimal SeatExtraTotal { get; set; }
    public decimal ExtrasTotal    { get; set; }
    public decimal GrandTotal     { get; set; }

    // Refund information (for cancelled bookings)
    /// <summary>Total refund amount (USD). Non-zero only for cancelled bookings.</summary>
    public decimal RefundAmount { get; set; }

    // Exchange rate snapshot (captured at booking creation time)
    /// <summary>USD to AZN exchange rate at booking creation time (immutable).</summary>
    public decimal? ExchangeRateAZN { get; set; }
    /// <summary>USD to EUR exchange rate at booking creation time (immutable).</summary>
    public decimal? ExchangeRateEUR { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Extra selections for one passenger in the response.
/// </summary>
public class PassengerExtrasResponse
{
    public int PassengerIndex { get; set; }

    /// <summary>
    /// Full name of this passenger, sourced from SeatReservation.PassengerName
    /// (stored at seat reservation time from the checkout passenger form).
    /// Null/empty when the name was not captured.
    /// </summary>
    public string? PassengerName { get; set; }

    /// <summary>All baggage selections for this passenger.</summary>
    public List<BookingExtraDto> Baggage    { get; set; } = new();

    /// <summary>Meal selection for this passenger (null if none).</summary>
    public BookingExtraDto? Meal       { get; set; }

    /// <summary>Assistance selection for this passenger (null if none).</summary>
    public BookingExtraDto? Assistance { get; set; }

    /// <summary>Sum of all extra prices for this passenger (USD).</summary>
    public decimal PassengerExtrasTotal { get; set; }
}

/// <summary>Single extra option reference in a response.</summary>
public class BookingExtraDto
{
    public int     Id    { get; set; }
    public string  Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
