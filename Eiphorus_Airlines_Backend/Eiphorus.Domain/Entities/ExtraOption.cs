using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Bagaj, yemek veya yardım gibi ek hizmet seçeneklerini temsil eder.
/// </summary>
public class ExtraOption
{
    public int Id { get; set; }

    /// <summary>Hizmet kategorisi: Baggage, Meal veya Assistance.</summary>
    public ExtraCategory Category { get; set; }

    /// <summary>Seçenek başlığı. Örn: "20 kg Checked Bag"</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Kısa açıklama. Örn: "One additional checked baggage."</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Ek ücret (USD). 0 = ücretsiz dahil seçenek.</summary>
    public decimal Price { get; set; }

    // Navigation properties
    public ICollection<BookingExtra> BookingExtras { get; set; } = new List<BookingExtra>();
}
