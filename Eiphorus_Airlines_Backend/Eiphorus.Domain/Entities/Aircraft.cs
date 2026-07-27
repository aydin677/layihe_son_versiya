namespace Eiphorus.Domain.Entities;

/// <summary>
/// Uçak modeli ve kabin konfigürasyonu.
/// Koltuk haritası bu entity üzerinden oluşturulur.
/// </summary>
public class Aircraft
{
    public int Id { get; set; }

    /// <summary>Uçak modeli. Örn: Airbus A320, Boeing 737-800</summary>
    public string Model { get; set; } = string.Empty;

    // Navigation properties
    public ICollection<AircraftCabin>   Cabins          { get; set; } = new List<AircraftCabin>();
    public ICollection<Flight>          Flights         { get; set; } = new List<Flight>();
    public ICollection<FlightSchedule>  FlightSchedules { get; set; } = new List<FlightSchedule>();
}
