using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Uçuş entity'si. Route, Schedule ve Price bilgileri doğrudan
/// property olarak tutulur (EF Core HasData seed uyumluluğu için).
/// </summary>
public class Flight
{
    public int Id { get; set; }

    public string Airline      { get; set; } = string.Empty;
    public string FlightNumber { get; set; } = string.Empty;

    // ── Route ────────────────────────────────────────────────
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo   { get; set; } = string.Empty;

    // ── Schedule ─────────────────────────────────────────────
    public TimeOnly DepartureTime    { get; set; }
    public TimeOnly ArrivalTime      { get; set; }
    public int      DurationMinutes  { get; set; }

    // ── Prices ───────────────────────────────────────────────
    public string   PriceCurrency       { get; set; } = "USD";
    public decimal? PriceEconomy        { get; set; }
    public decimal? PricePremiumEconomy { get; set; }
    public decimal? PriceBusiness       { get; set; }
    public decimal? PriceFirst          { get; set; }

    // ── Trip & operation ─────────────────────────────────────
    public TripType TripType { get; set; }

    public DateOnly OperationStartDate { get; set; }
    public DateOnly OperationEndDate   { get; set; }

    /// <summary>1=Monday…7=Sunday (ISO 8601). JSON int array: "[1,2,3,4,5,6,7]"</summary>
    public string DaysOfWeekJson { get; set; } = string.Empty;

    public int         Stops  { get; set; }
    public FlightStatus Status { get; set; } = FlightStatus.Active;

    // ── Foreign keys ─────────────────────────────────────────
    public int     AircraftId         { get; set; }
    public Aircraft Aircraft          { get; set; } = null!;

    public int     DepartureAirportId  { get; set; }
    public Airport DepartureAirport    { get; set; } = null!;

    public int     ArrivalAirportId    { get; set; }
    public Airport ArrivalAirport      { get; set; } = null!;

    // ── Navigation ───────────────────────────────────────────
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Seat>    Seats    { get; set; } = new List<Seat>();
}
