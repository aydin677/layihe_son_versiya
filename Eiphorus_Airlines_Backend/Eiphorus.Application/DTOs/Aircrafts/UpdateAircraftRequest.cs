namespace Eiphorus.Application.DTOs.Aircrafts;

/// <summary>
/// Request DTO for updating an existing aircraft.
/// </summary>
public class UpdateAircraftRequest
{
    public string Model { get; set; } = string.Empty;
    
    public List<CreateAircraftCabinDto> Cabins { get; set; } = new();
}
