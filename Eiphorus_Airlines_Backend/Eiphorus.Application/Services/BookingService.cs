using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Rezervasyon oluşturma, sorgulama ve iptal servis implementasyonu.
/// Onion Architecture: Controller → BookingService → IBookingRepository/IFlightRepository/ISeatRepository → EF
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IFlightRepository  _flightRepository;
    private readonly ISeatRepository    _seatRepository;
    private readonly IUnitOfWork        _unitOfWork;

    public BookingService(
        IBookingRepository bookingRepository,
        IFlightRepository  flightRepository,
        ISeatRepository    seatRepository,
        IUnitOfWork        unitOfWork)
    {
        _bookingRepository = bookingRepository;
        _flightRepository  = flightRepository;
        _seatRepository    = seatRepository;
        _unitOfWork        = unitOfWork;
    }

    // ── Create ───────────────────────────────────────────────
    public async Task<BookingResponse> CreateBookingAsync(
        string userId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        var flight = await _flightRepository.GetByIdAsync(request.FlightId, cancellationToken)
            ?? throw new KeyNotFoundException($"Flight {request.FlightId} not found.");

        if (!Enum.TryParse<CabinClass>(
                request.CabinClass.Replace(" ", ""), ignoreCase: true, out var cabin))
            throw new ArgumentException($"Invalid cabin class: {request.CabinClass}");

        var tripType = request.TripType.ToLowerInvariant() == "round-trip"
            ? TripType.RoundTrip : TripType.OneWay;

        decimal ticketUnitPrice = cabin switch
        {
            CabinClass.Economy        => flight.PriceEconomy        ?? 0,
            CabinClass.PremiumEconomy => flight.PricePremiumEconomy ?? 0,
            CabinClass.Business       => flight.PriceBusiness       ?? 0,
            CabinClass.First          => flight.PriceFirst          ?? 0,
            _                         => 0
        };
        decimal ticketPrice = ticketUnitPrice * request.PassengerCount;

        SeatType? selectedSeatType = null;
        if (!string.IsNullOrWhiteSpace(request.SelectedSeatType) &&
            Enum.TryParse<SeatType>(request.SelectedSeatType, ignoreCase: true, out var st))
            selectedSeatType = st;

        // Extras listesi
        var extraIds = new int?[] { request.BaggageOptionId, request.MealOptionId, request.AssistanceOptionId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        // Booking entity oluştur (extras navigation ile birlikte)
        var booking = new Booking
        {
            BookingReference = GenerateReference(),
            UserId           = userId,
            FlightId         = flight.Id,
            CabinClass       = cabin,
            TripType         = tripType,
            PassengerCount   = request.PassengerCount,
            DepartureDate    = request.DepartureDate,
            ReturnDate       = request.ReturnDate,
            SelectedSeat     = request.SelectedSeat,
            SelectedSeatType = selectedSeatType,
            TicketPrice      = ticketPrice,
            ExtrasTotal      = 0,
            GrandTotal       = ticketPrice,
            Status           = BookingStatus.Confirmed,
            CreatedAt        = DateTime.UtcNow,
            Extras           = extraIds.Select(id => new BookingExtra
            {
                ExtraOptionId = id,
                PriceSnapshot = 0
            }).ToList()
        };

        await _bookingRepository.AddAsync(booking, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Koltuk rezerve et
        if (!string.IsNullOrWhiteSpace(request.SelectedSeat))
        {
            var seat = await _seatRepository.GetSeatByCodeAsync(
                flight.Id, request.SelectedSeat, cancellationToken);
            if (seat is not null && seat.Status == SeatStatus.Available)
            {
                seat.Status = SeatStatus.Reserved;
                _seatRepository.Update(seat);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return BuildResponse(booking, flight);
    }

    // ── Get By Reference ─────────────────────────────────────
    public async Task<BookingResponse?> GetBookingByReferenceAsync(
        string bookingReference,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken);
        return booking is null ? null : BuildResponse(booking, booking.Flight);
    }

    // ── Get User Bookings ────────────────────────────────────
    public async Task<IEnumerable<BookingResponse>> GetUserBookingsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var bookings = await _bookingRepository.GetByUserIdAsync(userId, cancellationToken);
        return bookings.Select(b => BuildResponse(b, b.Flight));
    }

    // ── Cancel ───────────────────────────────────────────────
    public async Task CancelBookingAsync(
        string bookingReference,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("You can only cancel your own bookings.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new InvalidOperationException("Booking is already cancelled.");

        booking.Status    = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
        {
            var seat = await _seatRepository.GetSeatByCodeAsync(
                booking.FlightId, booking.SelectedSeat, cancellationToken);
            if (seat is not null)
            {
                seat.Status = SeatStatus.Available;
                _seatRepository.Update(seat);
            }
        }

        _bookingRepository.Update(booking);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ── Helpers ──────────────────────────────────────────────
    private static string GenerateReference()
        => $"BK-{DateTime.UtcNow.Year}{Random.Shared.Next(10000, 99999)}";

    private static BookingResponse BuildResponse(Booking booking, Flight? flight)
    {
        flight ??= booking.Flight;
        var extras = booking.Extras?.ToList() ?? new List<BookingExtra>();

        BookingExtraDto? baggage = null, meal = null, assistance = null;

        foreach (var be in extras.Where(e => e.ExtraOption is not null))
        {
            var dto = new BookingExtraDto
            {
                Id    = be.ExtraOption!.Id,
                Title = be.ExtraOption.Title,
                Price = be.ExtraOption.Price
            };
            switch (be.ExtraOption.Category)
            {
                case ExtraCategory.Baggage:    baggage    = dto; break;
                case ExtraCategory.Meal:       meal       = dto; break;
                case ExtraCategory.Assistance: assistance = dto; break;
            }
        }

        decimal extrasTotal = extras.Sum(e => e.ExtraOption?.Price ?? 0);

        return new BookingResponse
        {
            Id                = booking.Id,
            BookingReference  = booking.BookingReference,
            Status            = booking.Status.ToString(),
            PassengerFullName = booking.User is not null
                ? $"{booking.User.FirstName} {booking.User.LastName}"
                : string.Empty,
            PassengerCount    = booking.PassengerCount,
            Airline           = flight?.Airline        ?? string.Empty,
            FlightNumber      = flight?.FlightNumber   ?? string.Empty,
            From              = flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? string.Empty,
            To                = flight?.ArrivalAirport?.CityEn  ?? flight?.RouteTo   ?? string.Empty,
            Aircraft          = flight?.Aircraft?.Model       ?? string.Empty,
            CabinClass        = booking.CabinClass.ToString(),
            TripType          = booking.TripType.ToString(),
            DepartureDate     = booking.DepartureDate.ToString("yyyy-MM-dd"),
            ReturnDate        = booking.ReturnDate?.ToString("yyyy-MM-dd"),
            SelectedSeat      = booking.SelectedSeat,
            SelectedSeatType  = booking.SelectedSeatType?.ToString(),
            Baggage           = baggage,
            Meal              = meal,
            Assistance        = assistance,
            TicketPrice       = booking.TicketPrice,
            ExtrasTotal       = extrasTotal,
            GrandTotal        = booking.TicketPrice + extrasTotal,
            CreatedAt         = booking.CreatedAt
        };
    }
}
