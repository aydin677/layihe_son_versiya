using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Configurable default pricing for seat types.
/// Admin can set base prices for Window, Middle, Aisle seats.
/// These prices are applied to seats when flights are generated.
/// </summary>
public class SeatTypePricing
{
    public int Id { get; set; }

    /// <summary>Type of seat: Window, Aisle, Middle</summary>
    public SeatType SeatType { get; set; }

    /// <summary>Additional price for this seat type in USD. 0 means free.</summary>
    public decimal Price { get; set; }

    /// <summary>Currency is always USD</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>When this pricing was last updated</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
