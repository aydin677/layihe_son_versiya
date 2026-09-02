using Eiphorus.Application.DTOs.Bookings;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Rezervasyon oluşturma, sorgulama ve iptal servis contract'ı.
/// </summary>
public interface IBookingService
{
    Task<BookingResponse> CreateBookingAsync(
        string userId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<BookingResponse?> GetBookingByReferenceAsync(
        string bookingReference,
        CancellationToken cancellationToken = default);

    /// <summary>Look up a booking by its integer primary key.</summary>
    Task<BookingResponse?> GetBookingByIdAsync(
        int bookingId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a Pending booking as Confirmed after successful payment.
    /// Must only be called from PaymentsController after Stripe verification succeeds.
    /// </summary>
    Task ConfirmBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<BookingResponse>> GetUserBookingsAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task CancelBookingAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a cancelled or completed-flight booking from the user's account view.
    /// Only the booking owner can delete their own booking.
    /// </summary>
    Task DeleteBookingAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Hides a cancelled booking from the user's My Account view (soft delete).
    /// The booking remains in the database and visible to admins.
    /// Only the booking owner can hide their own cancelled bookings.
    /// </summary>
    Task HideBookingAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a Confirmed booking as CheckedIn.
    /// Sets IsCheckedIn = true on all associated SeatReservations.
    /// Only the booking owner may check in.
    /// Only Confirmed bookings may be checked in.
    /// </summary>
    Task CheckInBookingAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns cancellation eligibility and the refundable amount for a booking.
    /// Rules are based on time remaining until flight departure:
    ///   > 7 days  → 100 % of ticket price
    ///   24h – 7d  →  80 % of ticket price
    ///   3h  – 24h →  50 % of ticket price
    ///   &lt; 3h / checked-in → not cancellable
    /// Seat surcharge and extras are never refunded.
    /// </summary>
    Task<CancellationEligibilityResponse> GetCancellationEligibilityAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default);
}
