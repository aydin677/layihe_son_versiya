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
    public decimal TicketPrice  { get; set; }
    public decimal ExtrasTotal  { get; set; }
    public decimal GrandTotal   { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Extra selections for one passenger in the response.
/// </summary>
public class PassengerExtrasResponse
{
    public int PassengerIndex { get; set; }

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
