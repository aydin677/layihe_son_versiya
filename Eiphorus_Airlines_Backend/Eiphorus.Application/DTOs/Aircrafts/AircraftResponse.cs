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
