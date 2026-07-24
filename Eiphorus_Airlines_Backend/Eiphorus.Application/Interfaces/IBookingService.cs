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

    Task<IEnumerable<BookingResponse>> GetUserBookingsAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task CancelBookingAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default);
}
