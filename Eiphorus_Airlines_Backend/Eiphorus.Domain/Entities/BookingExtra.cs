namespace Eiphorus.Domain.Entities;

/// <summary>
/// A single extra-service line attached to a booking.
/// PassengerIndex (0-based) identifies which passenger this line belongs to.
/// Quantity allows multiple units of the same option (e.g. 2 × 20 kg bag
/// for the same passenger). Default is 1.
/// </summary>
public class BookingExtra
{
    public int Id { get; set; }

    public int     BookingId { get; set; }
    public Booking Booking   { get; set; } = null!;

    public int         ExtraOptionId { get; set; }
    public ExtraOption ExtraOption   { get; set; } = null!;

    /// <summary>
    /// 0-based index of the passenger this extra belongs to.
    /// 0 = first passenger, 1 = second passenger, etc.
    /// Default 0 keeps backward compatibility with pre-migration rows.
    /// </summary>
    public int PassengerIndex { get; set; } = 0;

    /// <summary>
    /// Number of units for this line. Always 1 for Meal and Assistance.
    /// May be > 1 for Baggage if the same bag type is added multiple times
    /// (uncommon — model supports it for completeness).
    /// </summary>
    public int Quantity { get; set; } = 1;

    /// <summary>
    /// Price snapshot at booking time (USD).
    /// Protects against future price changes on the ExtraOption.
    /// </summary>
    public decimal PriceSnapshot { get; set; }
}
