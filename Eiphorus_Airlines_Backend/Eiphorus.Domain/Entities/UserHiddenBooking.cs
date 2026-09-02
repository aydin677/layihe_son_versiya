namespace Eiphorus.Domain.Entities;

/// <summary>
/// Tracks which cancelled bookings a user has chosen to hide from their My Account view.
/// This is a user-specific soft delete that does not affect admin visibility or reports.
/// </summary>
public class UserHiddenBooking
{
    public int Id { get; set; }

    /// <summary>User who hid this booking from their view.</summary>
    public string UserId { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;

    /// <summary>The booking that was hidden.</summary>
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    /// <summary>When the user hid this booking.</summary>
    public DateTime HiddenAt { get; set; } = DateTime.UtcNow;
}
