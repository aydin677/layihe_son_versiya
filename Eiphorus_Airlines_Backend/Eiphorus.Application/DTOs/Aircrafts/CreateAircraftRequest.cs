namespace Eiphorus.Application.DTOs.Aircrafts;

/// <summary>
/// Request DTO for creating a new aircraft with cabin configurations.
/// </summary>
public class CreateAircraftRequest
{
    public string Model { get; set; } = string.Empty;
    
    public List<CreateAircraftCabinDto> Cabins { get; set; } = new();
}

public class CreateAircraftCabinDto
{
    public string CabinClass { get; set; } = string.Empty;
    public string Layout { get; set; } = string.Empty;
    public int Rows { get; set; }
    
    public List<string> SeatLetters { get; set; } = new();
    public List<string> WindowSeats { get; set; } = new();
    public List<string> AisleSeats { get; set; } = new();
    public List<string> MiddleSeats { get; set; } = new();
}
