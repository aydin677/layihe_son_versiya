using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Helpers;

/// <summary>
/// Separates check-in state from reservation state. Legacy rows that stored
/// CheckedIn in Booking.Status remain readable without changing their history.
/// </summary>
public static class BookingCheckInHelper
{
    public static bool IsCompleted(Booking booking) =>
        booking.Status == BookingStatus.CheckedIn ||
        booking.SeatReservations?.Any(seat => seat.IsCheckedIn) == true;

    public static string GetDisplayStatus(Booking booking) =>
        IsCompleted(booking) ? "Completed" : "NotCompleted";

    public static BookingStatus GetReservationStatus(Booking booking) =>
        booking.Status == BookingStatus.CheckedIn
            ? BookingStatus.Confirmed
            : booking.Status;
}
