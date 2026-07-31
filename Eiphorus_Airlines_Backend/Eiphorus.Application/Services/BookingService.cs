using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Booking creation, retrieval and cancellation.
///
/// Extra assignment logic (new model):
///   - CreateBookingRequest.PassengerExtras contains per-passenger selections.
///   - Each PassengerExtrasRequest maps to one or more BookingExtra rows
///     with PassengerIndex set to the passenger's 0-based index.
///   - Baggage: multiple ExtraOption IDs allowed per passenger → one BookingExtra per ID.
///   - Meal:    at most one ExtraOption ID per passenger.
///   - Assist:  at most one ExtraOption ID per passenger.
///   - ExtrasTotal = sum of (ExtraOption.Price × Quantity) for every BookingExtra row.
///
/// Legacy fallback:
///   - When PassengerExtras is empty, the legacy BaggageOptionId / MealOptionId /
///     AssistanceOptionId fields are used and assigned to PassengerIndex = 0.
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingRepository       _bookingRepository;
    private readonly IFlightRepository        _flightRepository;
    private readonly ISeatRepository          _seatRepository;
    private readonly IRepository<ExtraOption> _extraOptionRepository;
    private readonly IUnitOfWork              _unitOfWork;

    public BookingService(
        IBookingRepository       bookingRepository,
        IFlightRepository        flightRepository,
        ISeatRepository          seatRepository,
        IRepository<ExtraOption> extraOptionRepository,
        IUnitOfWork              unitOfWork)
    {
        _bookingRepository     = bookingRepository;
        _flightRepository      = flightRepository;
        _seatRepository        = seatRepository;
        _extraOptionRepository = extraOptionRepository;
        _unitOfWork            = unitOfWork;
    }

    // ── Create ───────────────────────────────────────────────────────
    public async Task<BookingResponse> CreateBookingAsync(
        string                userId,
        CreateBookingRequest  request,
        CancellationToken     cancellationToken = default)
    {
        // ── Flight ────────────────────────────────────────────────────
        var flight = await _flightRepository.GetByIdAsync(request.FlightId, cancellationToken)
            ?? throw new KeyNotFoundException($"Flight {request.FlightId} not found.");

        if (!Enum.TryParse<CabinClass>(
                request.CabinClass.Replace(" ", ""), ignoreCase: true, out var cabin))
            throw new ArgumentException($"Invalid cabin class: {request.CabinClass}");

        var tripType = request.TripType.ToLowerInvariant() == "round-trip"
            ? TripType.RoundTrip : TripType.OneWay;

        // ── Ticket price ───────────────────────────────────────────────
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

        // ── Build BookingExtra rows ─────────────────────────────────────
        var extraRows = new List<BookingExtra>();

        if (request.PassengerExtras.Count > 0)
        {
            // ── New per-passenger model ────────────────────────────────
            // Validate: passenger indices must be in [0, PassengerCount)
            foreach (var pax in request.PassengerExtras)
            {
                if (pax.PassengerIndex < 0 || pax.PassengerIndex >= request.PassengerCount)
                    throw new ArgumentException(
                        $"PassengerIndex {pax.PassengerIndex} is out of range " +
                        $"(PassengerCount = {request.PassengerCount}).");

                // Meal: max one per passenger
                if (pax.BaggageOptionIds.Count == 0
                    && pax.MealOptionId is null
                    && pax.AssistanceOptionId is null)
                    continue;   // passenger has no extras — skip

                // Baggage (multiple allowed)
                foreach (var bagId in pax.BaggageOptionIds.Distinct())
                {
                    var opt = await _extraOptionRepository.GetByIdAsync(bagId, cancellationToken)
                        ?? throw new KeyNotFoundException($"ExtraOption {bagId} not found.");
                    if (opt.Category != ExtraCategory.Baggage)
                        throw new ArgumentException(
                            $"ExtraOption {bagId} is not a Baggage option.");
                    extraRows.Add(new BookingExtra
                    {
                        ExtraOptionId  = opt.Id,
                        PassengerIndex = pax.PassengerIndex,
                        Quantity       = 1,
                        PriceSnapshot  = opt.Price
                    });
                }

                // Meal (max 1)
                if (pax.MealOptionId.HasValue)
                {
                    var opt = await _extraOptionRepository.GetByIdAsync(pax.MealOptionId.Value, cancellationToken)
                        ?? throw new KeyNotFoundException($"ExtraOption {pax.MealOptionId} not found.");
                    if (opt.Category != ExtraCategory.Meal)
                        throw new ArgumentException(
                            $"ExtraOption {pax.MealOptionId} is not a Meal option.");
                    extraRows.Add(new BookingExtra
                    {
                        ExtraOptionId  = opt.Id,
                        PassengerIndex = pax.PassengerIndex,
                        Quantity       = 1,
                        PriceSnapshot  = opt.Price
                    });
                }

                // Assistance (max 1)
                if (pax.AssistanceOptionId.HasValue)
                {
                    var opt = await _extraOptionRepository.GetByIdAsync(pax.AssistanceOptionId.Value, cancellationToken)
                        ?? throw new KeyNotFoundException($"ExtraOption {pax.AssistanceOptionId} not found.");
                    if (opt.Category != ExtraCategory.Assistance)
                        throw new ArgumentException(
                            $"ExtraOption {pax.AssistanceOptionId} is not an Assistance option.");
                    extraRows.Add(new BookingExtra
                    {
                        ExtraOptionId  = opt.Id,
                        PassengerIndex = pax.PassengerIndex,
                        Quantity       = 1,
                        PriceSnapshot  = opt.Price
                    });
                }
            }
        }
        else
        {
            // ── Legacy single-option fallback ─────────────────────────
            var legacyIds = new int?[]
            {
                request.BaggageOptionId,
                request.MealOptionId,
                request.AssistanceOptionId
            };
            foreach (var id in legacyIds.Where(id => id.HasValue).Select(id => id!.Value).Distinct())
            {
                extraRows.Add(new BookingExtra
                {
                    ExtraOptionId  = id,
                    PassengerIndex = 0,
                    Quantity       = 1,
                    PriceSnapshot  = 0   // will be resolved by BuildResponse from ExtraOption.Price
                });
            }
        }

        decimal extrasTotal = extraRows.Sum(e => e.PriceSnapshot * e.Quantity);

        // ── Persist booking ────────────────────────────────────────────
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
            ExtrasTotal      = extrasTotal,
            GrandTotal       = ticketPrice + extrasTotal,
            Status           = BookingStatus.Confirmed,
            CreatedAt        = DateTime.UtcNow,
            Extras           = extraRows
        };

        await _bookingRepository.AddAsync(booking, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // ── Reserve selected seat(s) ───────────────────────────────────
        if (!string.IsNullOrWhiteSpace(request.SelectedSeat))
        {
            foreach (var code in request.SelectedSeat.Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    flight.Id, code, cancellationToken);
                if (seat is not null && seat.Status == SeatStatus.Available)
                {
                    seat.Status = SeatStatus.Reserved;
                    _seatRepository.Update(seat);
                }
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return BuildResponse(booking, flight);
    }

    // ── Get by reference ─────────────────────────────────────────────
    public async Task<BookingResponse?> GetBookingByReferenceAsync(
        string            bookingReference,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken);
        return booking is null ? null : BuildResponse(booking, booking.Flight);
    }

    // ── Get user bookings ────────────────────────────────────────────
    public async Task<IEnumerable<BookingResponse>> GetUserBookingsAsync(
        string            userId,
        CancellationToken cancellationToken = default)
    {
        var bookings = await _bookingRepository.GetByUserIdAsync(userId, cancellationToken);
        return bookings.Select(b => BuildResponse(b, b.Flight));
    }

    // ── Cancel ───────────────────────────────────────────────────────
    public async Task CancelBookingAsync(
        string            bookingReference,
        string            userId,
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
            foreach (var code in booking.SelectedSeat.Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId, code, cancellationToken);
                if (seat is not null)
                {
                    seat.Status = SeatStatus.Available;
                    _seatRepository.Update(seat);
                }
            }
        }

        _bookingRepository.Update(booking);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ── Helpers ──────────────────────────────────────────────────────
    private static string GenerateReference()
        => $"BK-{DateTime.UtcNow.Year}{Random.Shared.Next(10000, 99999)}";

    /// <summary>
    /// Build the response DTO from a fully-loaded Booking entity.
    ///
    /// Per-passenger breakdown:
    ///   - Group BookingExtra rows by PassengerIndex.
    ///   - Within each group split by ExtraOption.Category.
    ///
    /// Legacy aggregated fields (Baggage, Meal, Assistance):
    ///   - First occurrence of each category across all passengers.
    ///   - Kept for backward-compatible rendering in check_out.js.
    /// </summary>
    private static BookingResponse BuildResponse(Booking booking, Flight? flight)
    {
        flight ??= booking.Flight;
        var extras = (booking.Extras?.ToList() ?? new List<BookingExtra>())
            .Where(e => e.ExtraOption is not null)
            .ToList();

        // ── Per-passenger breakdown ────────────────────────────────────
        var paxMap = extras
            .GroupBy(e => e.PassengerIndex)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var baggage = g
                    .Where(e => e.ExtraOption!.Category == ExtraCategory.Baggage)
                    .Select(e => new BookingExtraDto
                    {
                        Id    = e.ExtraOption!.Id,
                        Title = e.ExtraOption.Title,
                        Price = e.PriceSnapshot > 0 ? e.PriceSnapshot : e.ExtraOption.Price
                    })
                    .ToList();

                var meal = g
                    .Where(e => e.ExtraOption!.Category == ExtraCategory.Meal)
                    .Select(e => new BookingExtraDto
                    {
                        Id    = e.ExtraOption!.Id,
                        Title = e.ExtraOption.Title,
                        Price = e.PriceSnapshot > 0 ? e.PriceSnapshot : e.ExtraOption.Price
                    })
                    .FirstOrDefault();

                var assistance = g
                    .Where(e => e.ExtraOption!.Category == ExtraCategory.Assistance)
                    .Select(e => new BookingExtraDto
                    {
                        Id    = e.ExtraOption!.Id,
                        Title = e.ExtraOption.Title,
                        Price = e.PriceSnapshot > 0 ? e.PriceSnapshot : e.ExtraOption.Price
                    })
                    .FirstOrDefault();

                decimal paxTotal = baggage.Sum(b => b.Price)
                                 + (meal?.Price ?? 0)
                                 + (assistance?.Price ?? 0);

                return new PassengerExtrasResponse
                {
                    PassengerIndex      = g.Key,
                    Baggage             = baggage,
                    Meal                = meal,
                    Assistance          = assistance,
                    PassengerExtrasTotal = paxTotal
                };
            })
            .ToList();

        // ── Legacy single fields (first of each category) ─────────────
        BookingExtraDto? legacyBag  = null;
        BookingExtraDto? legacyMeal = null;
        BookingExtraDto? legacyAsst = null;

        foreach (var e in extras)
        {
            var dto = new BookingExtraDto
            {
                Id    = e.ExtraOption!.Id,
                Title = e.ExtraOption.Title,
                Price = e.PriceSnapshot > 0 ? e.PriceSnapshot : e.ExtraOption.Price
            };
            switch (e.ExtraOption.Category)
            {
                case ExtraCategory.Baggage    when legacyBag  is null: legacyBag  = dto; break;
                case ExtraCategory.Meal       when legacyMeal is null: legacyMeal = dto; break;
                case ExtraCategory.Assistance when legacyAsst is null: legacyAsst = dto; break;
            }
        }

        decimal extrasTotal = extras.Sum(e =>
            (e.PriceSnapshot > 0 ? e.PriceSnapshot : (e.ExtraOption?.Price ?? 0)) * e.Quantity);

        return new BookingResponse
        {
            Id                = booking.Id,
            BookingReference  = booking.BookingReference,
            Status            = booking.Status.ToString(),
            PassengerFullName = booking.User is not null
                ? $"{booking.User.FirstName} {booking.User.LastName}"
                : string.Empty,
            PassengerCount    = booking.PassengerCount,
            Airline           = flight?.Airline      ?? string.Empty,
            FlightNumber      = flight?.FlightNumber ?? string.Empty,
            From              = flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? string.Empty,
            To                = flight?.ArrivalAirport?.CityEn  ?? flight?.RouteTo   ?? string.Empty,
            Aircraft          = flight?.Aircraft?.Model      ?? string.Empty,
            CabinClass        = booking.CabinClass.ToString(),
            TripType          = booking.TripType.ToString(),
            DepartureDate     = booking.DepartureDate.ToString("yyyy-MM-dd"),
            ReturnDate        = booking.ReturnDate?.ToString("yyyy-MM-dd"),
            SelectedSeat      = booking.SelectedSeat,
            SelectedSeatType  = booking.SelectedSeatType?.ToString(),
            PassengerExtras   = paxMap,
            Baggage           = legacyBag,
            Meal              = legacyMeal,
            Assistance        = legacyAsst,
            TicketPrice       = booking.TicketPrice,
            ExtrasTotal       = extrasTotal,
            GrandTotal        = booking.TicketPrice + extrasTotal,
            CreatedAt         = booking.CreatedAt
        };
    }
}
