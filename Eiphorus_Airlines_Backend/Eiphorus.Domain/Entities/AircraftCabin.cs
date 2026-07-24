using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Bir uçağın belirli bir kabin sınıfına ait koltuk konfigürasyonu.
/// Örn: Airbus A320 Economy → 3-3 layout, 30 sıra, A-B-C-D-E-F harfleri.
/// </summary>
public class AircraftCabin
{
    public int Id { get; set; }

    public int AircraftId { get; set; }
    public Aircraft Aircraft { get; set; } = null!;

    public CabinClass CabinClass { get; set; }

    /// <summary>Koltuk düzeni. Örn: "3-3", "2-2"</summary>
    public string Layout { get; set; } = string.Empty;

    /// <summary>Toplam koltuk sırası sayısı.</summary>
    public int Rows { get; set; }

    /// <summary>
    /// Sıradaki koltuk harfleri. JSON array olarak saklanır.
    /// Örn: ["A","B","C","D","E","F"]
    /// </summary>
    public string SeatLettersJson { get; set; } = string.Empty;

    /// <summary>
    /// Pencere kenarı koltuk harfleri. JSON array olarak saklanır.
    /// Örn: ["A","F"]
    /// </summary>
    public string WindowSeatsJson { get; set; } = string.Empty;

    /// <summary>
    /// Koridor kenarı koltuk harfleri. JSON array olarak saklanır.
    /// Örn: ["C","D"]
    /// </summary>
    public string AisleSeatsJson { get; set; } = string.Empty;

    /// <summary>
    /// Orta koltuk harfleri. JSON array olarak saklanır.
    /// Örn: ["B","E"]
    /// </summary>
    public string MiddleSeatsJson { get; set; } = string.Empty;
}
