namespace Eiphorus.Domain.Entities;

/// <summary>
/// Bir rezervasyona bağlı ek hizmet seçimi (bagaj, yemek veya yardım).
/// Booking ile ExtraOption arasındaki many-to-many ilişkisini yönetir.
/// </summary>
public class BookingExtra
{
    public int Id { get; set; }

    public int     BookingId { get; set; }
    public Booking Booking   { get; set; } = null!;

    public int         ExtraOptionId { get; set; }
    public ExtraOption ExtraOption   { get; set; } = null!;

    /// <summary>
    /// Extra'nın rezervasyon anındaki fiyatı (fiyat değişikliklerine karşı korunmak için snapshot).
    /// </summary>
    public decimal PriceSnapshot { get; set; }
}
