namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin panel booking list item response.
/// Used for the bookings table in the admin panel.
/// </summary>
public class AdminBookingListItemResponse
{
    /// <summary>Booking reference (e.g. BK-202623840)</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Owner full name (from user or stored in booking if user deleted)</summary>
    public string OwnerFullName { get; set; } = string.Empty;

    /// <summary>Total number of passengers in this booking</summary>
    public int PassengerCount { get; set; }

    /// <summary>Flight number (e.g. EA101)</summary>
    public string FlightNumber { get; set; } = string.Empty;

    /// <summary>Booking status (Pending, Confirmed, CheckedIn, Cancelled)</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Reservation status, independent from the flight lifecycle.</summary>
    public string ReservationStatus { get; set; } = string.Empty;

    /// <summary>Current flight status.</summary>
    public string FlightStatus { get; set; } = string.Empty;

    /// <summary>Whether online check-in has been completed.</summary>
    public string CheckInStatus { get; set; } = "NotCompleted";

    /// <summary>When the booking was created (UTC)</summary>
    public DateTime CreatedAt { get; set; }
}
