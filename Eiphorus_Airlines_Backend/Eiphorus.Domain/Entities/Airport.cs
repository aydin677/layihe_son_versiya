namespace Eiphorus.Domain.Entities;

/// <summary>
/// IATA kodu, şehir ve ülke bilgisini içeren havalimanı entity'si.
/// Airports API ve uçuş arama dropdown'ları için kullanılır.
/// </summary>
public class Airport
{
    public int Id { get; set; }

    /// <summary>IATA havalimanı kodu. Örn: GYD, IST, LHR</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Havalimanının tam adı. Örn: Heydar Aliyev International Airport</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Şehir adı. Örn: Baku</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>Ülke adı. Örn: Azerbaijan</summary>
    public string Country { get; set; } = string.Empty;

    // Navigation properties
    public ICollection<Flight> DepartureFlights { get; set; } = new List<Flight>();
    public ICollection<Flight> ArrivalFlights   { get; set; } = new List<Flight>();
}
