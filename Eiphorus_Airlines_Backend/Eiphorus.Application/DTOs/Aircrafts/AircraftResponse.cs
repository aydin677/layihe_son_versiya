namespace Eiphorus.Application.DTOs.Aircrafts;

/// <summary>
/// Uçak ve kabin konfigürasyonu yanıt DTO'su.
/// Frontend aircrafts/{model}.json yapısıyla uyumludur.
/// </summary>
public class AircraftResponse
{
    public int    Id    { get; set; }
    public string Model { get; set; } = string.Empty;

    public List<AircraftCabinDto> Cabins { get; set; } = new();
    
    /// <summary>
    /// Number of non-cancelled flights using this aircraft (Scheduled, Boarding, Departed, Completed, Delayed).
    /// Excludes Cancelled flights.
    /// </summary>
    public int FlightCount { get; set; }
    
    /// <summary>
    /// Number of planned flights using this aircraft (status = Scheduled only).
    /// Used to determine if aircraft can be edited.
    /// </summary>
    public int PlannedFlightCount { get; set; }
    
    /// <summary>
    /// Number of in-progress flights using this aircraft (status = Departed only).
    /// Used to determine if aircraft can be edited or deleted.
    /// </summary>
    public int InProgressFlightCount { get; set; }
}

public class AircraftCabinDto
{
    public string CabinClass  { get; set; } = string.Empty;
    public string Layout      { get; set; } = string.Empty;
    public int    Rows        { get; set; }

    public List<string> SeatLetters  { get; set; } = new();
    public List<string> WindowSeats  { get; set; } = new();
    public List<string> AisleSeats   { get; set; } = new();
    public List<string> MiddleSeats  { get; set; } = new();
}
