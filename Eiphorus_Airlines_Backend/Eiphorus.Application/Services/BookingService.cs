using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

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
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<BookingExtra> _bookingExtraRepository;
    private readonly IRepository<SeatHold>    _seatHoldRepository;
    private readonly ISystemSettingsRepository _systemSettingsRepository;
    private readonly IExchangeRateRepository  _exchangeRateRepository;
    private readonly IUnitOfWork              _unitOfWork;
    private readonly ILogger<BookingService>  _logger;

    public BookingService(
        IBookingRepository       bookingRepository,
        IFlightRepository        flightRepository,
        ISeatRepository          seatRepository,
        IRepository<ExtraOption> extraOptionRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<BookingExtra> bookingExtraRepository,
        IRepository<SeatHold>    seatHoldRepository,
        ISystemSettingsRepository systemSettingsRepository,
        IExchangeRateRepository  exchangeRateRepository,
        IUnitOfWork              unitOfWork,
        ILogger<BookingService>  logger)
    {
        _bookingRepository         = bookingRepository;
        _flightRepository          = flightRepository;
        _seatRepository            = seatRepository;
        _extraOptionRepository     = extraOptionRepository;
        _seatReservationRepository = seatReservationRepository;
        _bookingExtraRepository    = bookingExtraRepository;
        _seatHoldRepository        = seatHoldRepository;
        _systemSettingsRepository  = systemSettingsRepository;
        _exchangeRateRepository    = exchangeRateRepository;
        _unitOfWork                = unitOfWork;
        _logger                    = logger;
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
                if ((pax.BaggageOptionIds?.Count ?? 0) == 0
                    && pax.MealOptionId is null
                    && pax.AssistanceOptionId is null)
                    continue;   // passenger has no extras — skip

                // Baggage (multiple allowed)
                foreach (var bagId in (pax.BaggageOptionIds ?? new List<int>()).Distinct())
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

        // ── Capture current exchange rate snapshot ────────────────────
        var exchangeRates = await _exchangeRateRepository.GetAllRatesAsync(cancellationToken);
        decimal? exchangeRateAZN = exchangeRates.ContainsKey("AZN") ? exchangeRates["AZN"] : null;
        decimal? exchangeRateEUR = exchangeRates.ContainsKey("EUR") ? exchangeRates["EUR"] : null;

        // ── Capture current reservation policy snapshot ────────────────
        var systemSettings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);

        // ── Persist booking ────────────────────────────────────────────
        // Status is intentionally Pending here.
        // It becomes Confirmed only after payment succeeds (POST /api/payments/confirm).
        // Seats are reserved separately by POST /api/seats/reserve, also after payment.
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
            SeatExtraTotal   = request.SeatExtraTotal,
            ExtrasTotal      = extrasTotal,
            GrandTotal       = ticketPrice + request.SeatExtraTotal + extrasTotal,
            Status           = BookingStatus.Pending,   // ← always Pending until payment
            CreatedAt        = DateTime.UtcNow,
            ExchangeRateAZN  = exchangeRateAZN,         // ← Immutable snapshot
            ExchangeRateEUR  = exchangeRateEUR,         // ← Immutable snapshot
            // ── Policy snapshot (immutable after booking creation) ─────
            PolicyRefundOver7Days = systemSettings.RefundOver7Days,
            PolicyRefund24hTo7d = systemSettings.Refund24hTo7d,
            PolicyRefund3hTo24h = systemSettings.Refund3hTo24h,
            PolicyAllowCancellationUnder3h = systemSettings.AllowCancellationUnder3h,
            PolicyAllowCancellationAfterCheckin = systemSettings.AllowCancellationAfterCheckin,
            PolicyAcceptedAt = DateTime.UtcNow,
            Extras           = extraRows
        };

        await _bookingRepository.AddAsync(booking, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // NOTE: seats are NOT reserved here.
        // Seat reservation happens in SeatService.ReserveSeatAsync,
        // called by POST /api/seats/reserve AFTER payment confirmation.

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

    // ── Get by ID ─────────────────────────────────────────────────────
    public async Task<BookingResponse?> GetBookingByIdAsync(
        int               bookingId,
        CancellationToken cancellationToken = default)
    {
        // GetByIdAsync returns the entity without eager-loaded navigation;
        // use GetByReferenceAsync pattern via a raw lookup for the reference only.
        var booking = await _bookingRepository.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null) return null;
        // Flight navigation may not be loaded — GetByReferenceAsync does full include;
        // for the payment confirm path we only need BookingReference, so a minimal
        // response is sufficient.
        return new BookingResponse
        {
            Id               = booking.Id,
            BookingReference = booking.BookingReference,
            Status           = booking.Status.ToString(),
            PassengerCount   = booking.PassengerCount,
            TicketPrice      = booking.TicketPrice,
            SeatExtraTotal   = booking.SeatExtraTotal,
            ExtrasTotal      = booking.ExtrasTotal,
            GrandTotal       = booking.GrandTotal,
            DepartureDate    = booking.DepartureDate.ToString("yyyy-MM-dd"),
            ReturnDate       = booking.ReturnDate?.ToString("yyyy-MM-dd"),
            CabinClass       = booking.CabinClass.ToString(),
            TripType         = booking.TripType.ToString(),
            SelectedSeat     = booking.SelectedSeat,
            CreatedAt        = booking.CreatedAt
        };
    }

    // ── Confirm (post-payment) ────────────────────────────────────────
    public async Task ConfirmBookingAsync(
        int               bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingId} not found.");

        // Idempotent — already confirmed bookings are left unchanged
        if (booking.Status == BookingStatus.Confirmed) return;

        if (booking.Status == BookingStatus.Cancelled)
            throw new InvalidOperationException(
                $"Booking {bookingId} is cancelled and cannot be confirmed.");

        booking.Status    = BookingStatus.Confirmed;
        booking.UpdatedAt = DateTime.UtcNow;
        // No need to call Update(booking) - entity is already tracked as Modified
        await _unitOfWork.SaveChangesAsync(cancellationToken);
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

        // After check-in cancellation is never allowed
        if (booking.Status == BookingStatus.CheckedIn)
            throw new InvalidOperationException(
                "Cancellation is not allowed after online check-in has been completed.");

        // Check time-based cancellation eligibility
        var eligibility = await ComputeCancellationEligibilityAsync(booking, cancellationToken);
        if (!eligibility.CanCancel)
            throw new InvalidOperationException(
                eligibility.ReasonKey == "cancel_reason_after_checkin"
                    ? "Cancellation is not allowed after online check-in has been completed."
                    : "Cancellation is not allowed at this time.");

        booking.Status    = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;

        // 1. Release seats and mark them as Available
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

        // 2. Delete all SeatReservations for this booking
        // This prevents "Seat already reserved" errors when the seat is re-booked
        if (booking.SeatReservations?.Any() == true)
        {
            foreach (var seatReservation in booking.SeatReservations.ToList())
            {
                _seatReservationRepository.Remove(seatReservation);
            }
            // Clear the collection to prevent EF Core from trying to process already-removed entities
            booking.SeatReservations.Clear();
        }

        // ── DEBUG: Log all tracked entities before SaveChanges ────────
        _logger.LogWarning("=== CancelBookingAsync: Tracked entities before SaveChanges ===");
        var entries = _bookingRepository.GetType()
            .GetProperty("_context", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.GetValue(_bookingRepository) as Microsoft.EntityFrameworkCore.DbContext;
        
        if (entries != null)
        {
            foreach (var entry in entries.ChangeTracker.Entries())
            {
                _logger.LogWarning(
                    "Entity: {EntityType}, Key: {Key}, State: {State}",
                    entry.Metadata.ClrType.Name,
                    entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue ?? "NULL",
                    entry.State
                );
            }
        }
        _logger.LogWarning("=== End tracked entities ===");

        // No need to call Update(booking) - entity is already tracked as Modified
        // by EF Core when we changed its properties above
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ── Cancellation Eligibility ──────────────────────────────────────
    public async Task<CancellationEligibilityResponse> GetCancellationEligibilityAsync(
        string            bookingReference,
        string            userId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("You can only check eligibility for your own bookings.");

        return await ComputeCancellationEligibilityAsync(booking, cancellationToken);
    }

    /// <summary>
    /// Determines refund tier from time remaining until departure and SystemSettings.
    /// The booking's Flight must be loaded.
    /// </summary>
    private async Task<CancellationEligibilityResponse> ComputeCancellationEligibilityAsync(
        Booking booking,
        CancellationToken cancellationToken = default)
    {
        // Load system settings
        var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);

        // After check-in: check policy
        if (booking.Status == BookingStatus.CheckedIn)
        {
            return new CancellationEligibilityResponse
            {
                CanCancel             = settings.AllowCancellationAfterCheckin,
                RefundPercent         = 0,
                RefundAmount          = 0,
                ReasonKey             = "cancel_reason_after_checkin",
                DepartureUtc          = DateTime.MinValue,
                HoursUntilDeparture   = double.NegativeInfinity
            };
        }

        // Already cancelled
        if (booking.Status == BookingStatus.Cancelled)
        {
            return new CancellationEligibilityResponse
            {
                CanCancel             = false,
                RefundPercent         = 0,
                RefundAmount          = 0,
                ReasonKey             = "cancel_reason_already_cancelled",
                DepartureUtc          = DateTime.MinValue,
                HoursUntilDeparture   = double.NegativeInfinity
            };
        }

        // Compute departure UTC from the Flight entity when available
        DateTime departureUtc;
        if (booking.Flight is not null)
        {
            // FlightDate (DateOnly) + DepartureTime (TimeOnly) combined and treated as UTC
            departureUtc = booking.Flight.FlightDate
                .ToDateTime(booking.Flight.DepartureTime, DateTimeKind.Utc);
        }
        else
        {
            // Fallback: use stored DepartureDate at midnight UTC
            departureUtc = booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var now          = DateTime.UtcNow;
        var hoursLeft    = (departureUtc - now).TotalHours;
        var ticketPrice  = booking.TicketPrice;

        bool   canCancel;
        int    refundPercent;
        string reasonKey;

        if (hoursLeft < 0)
        {
            // Flight already departed
            canCancel     = false;
            refundPercent = 0;
            reasonKey     = "cancel_reason_departed";
        }
        else if (hoursLeft < 3)
        {
            // Less than 3 hours: check policy
            canCancel     = settings.AllowCancellationUnder3h;
            refundPercent = 0;
            reasonKey     = "cancel_reason_under_3h";
        }
        else if (hoursLeft < 24)
        {
            // 3-24 hours: use configured refund percentage
            canCancel     = true;
            refundPercent = settings.Refund3hTo24h;
            reasonKey     = "cancel_reason_3h_24h";
        }
        else if (hoursLeft < 24 * 7)
        {
            // 24 hours to 7 days: use configured refund percentage
            canCancel     = true;
            refundPercent = settings.Refund24hTo7d;
            reasonKey     = "cancel_reason_24h_7d";
        }
        else
        {
            // Over 7 days: use configured refund percentage
            canCancel     = true;
            refundPercent = settings.RefundOver7Days;
            reasonKey     = "cancel_reason_over_7d";
        }

        return new CancellationEligibilityResponse
        {
            CanCancel           = canCancel,
            RefundPercent       = refundPercent,
            RefundAmount        = canCancel ? Math.Round(ticketPrice * refundPercent / 100m, 2) : 0m,
            ReasonKey           = reasonKey,
            DepartureUtc        = departureUtc,
            HoursUntilDeparture = hoursLeft
        };
    }

    // ── Delete (permanent) ───────────────────────────────────────────
    /// <summary>
    /// Permanently removes a Cancelled booking from the database following the
    /// proper deletion order to ensure no orphan records remain:
    /// 1. Delete BookingExtras
    /// 2. Delete SeatReservations
    /// 3. Delete SeatHolds (only for seats belonging to this specific booking)
    /// 4. Release Seats (Status = Available)
    /// 5. Delete the Booking
    /// Only the owner may delete their own booking.
    /// Only bookings already in Cancelled status may be deleted.
    /// </summary>
    public async Task DeleteBookingAsync(
        string            bookingReference,
        string            userId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("You can only delete your own bookings.");

        if (booking.Status != BookingStatus.Cancelled)
            throw new InvalidOperationException(
                "Only cancelled bookings may be permanently deleted. " +
                "Cancel the booking first, then delete it.");

        // ── Delete child entities in the correct order ────────────────
        // Note: BookingExtras and SeatReservations have cascade delete configured,
        // so they will be automatically deleted when the Booking is deleted.
        // We only need to manually handle entities without cascade delete.

        // 1. Delete SeatHolds related to this booking's specific seats
        // Important: Delete by FlightId + SeatCode to avoid affecting other bookings
        // by the same user on the same flight
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
        {
            var seatCodes = booking.SelectedSeat.Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var code in seatCodes)
            {
                // Get the seat ID first
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId, code, cancellationToken);
                
                if (seat is not null)
                {
                    // Find any holds for this specific seat on this flight
                    var holds = (await _seatHoldRepository.GetAllAsync(cancellationToken))
                        .Where(h => h.FlightId == booking.FlightId && h.SeatId == seat.Id)
                        .ToList();
                    
                    foreach (var hold in holds)
                    {
                        _seatHoldRepository.Remove(hold);
                    }
                }
            }
        }

        // 2. Release Seats (mark as Available)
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

        // 3. Delete the Booking itself
        // Cascade delete will automatically remove BookingExtras and SeatReservations
        // Clear navigation properties to avoid EF Core trying to cascade delete already-handled entities
        if (booking.SeatReservations != null) booking.SeatReservations.Clear();
        if (booking.Extras != null) booking.Extras.Clear();
        
        _bookingRepository.Remove(booking);
        
        // ── DEBUG: Log all tracked entities before SaveChanges ────────
        _logger.LogWarning("=== DeleteBookingAsync: Tracked entities before SaveChanges ===");
        var entries = _bookingRepository.GetType()
            .GetProperty("_context", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.GetValue(_bookingRepository) as Microsoft.EntityFrameworkCore.DbContext;
        
        if (entries != null)
        {
            foreach (var entry in entries.ChangeTracker.Entries())
            {
                _logger.LogWarning(
                    "Entity: {EntityType}, Key: {Key}, State: {State}",
                    entry.Metadata.ClrType.Name,
                    entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue ?? "NULL",
                    entry.State
                );
            }
        }
        _logger.LogWarning("=== End tracked entities ===");
        
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ── Check-In ─────────────────────────────────────────────────────
    /// <summary>
    /// Marks a Confirmed booking as CheckedIn and sets IsCheckedIn = true
    /// on all SeatReservation rows belonging to this booking.
    /// </summary>
    public async Task CheckInBookingAsync(
        string            bookingReference,
        string            userId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("You can only check in to your own bookings.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new InvalidOperationException("Cancelled bookings cannot be checked in.");

        if (booking.Status == BookingStatus.CheckedIn)
            throw new InvalidOperationException("Booking is already checked in.");

        if (booking.Status != BookingStatus.Confirmed)
            throw new InvalidOperationException(
                $"Only Confirmed bookings can be checked in. Current status: {booking.Status}.");

        booking.Status    = BookingStatus.CheckedIn;
        booking.UpdatedAt = DateTime.UtcNow;

        // Mark all associated seat reservations as checked in
        if (booking.SeatReservations?.Any() == true)
        {
            foreach (var sr in booking.SeatReservations)
            {
                sr.IsCheckedIn = true;
                sr.UpdatedAt   = DateTime.UtcNow;
            }
        }

        // No need to call Update(booking) - entity is already tracked as Modified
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

        // ── Passenger name lookup from SeatReservations ───────────────
        // SeatReservation.PassengerName is set at seat-reservation time
        // from the checkout passenger form. Use PassengerIndex (0-based)
        // derived from the seat's position in the comma-separated SelectedSeat string.
        var passengerNames = new Dictionary<int, string>();
        if (booking.SeatReservations?.Any() == true)
        {
            // SeatReservations are ordered by CreatedAt; passenger 0 is the
            // first seat reserved (index 0), passenger 1 is the second, etc.
            var seatNames = booking.SeatReservations
                .OrderBy(sr => sr.CreatedAt)
                .ThenBy(sr => sr.Id)
                .Where(sr => !string.IsNullOrWhiteSpace(sr.PassengerName))
                .Select((sr, idx) => (idx, sr.PassengerName!))
                .ToList();
            foreach (var (idx, name) in seatNames)
                passengerNames[idx] = name;
        }

        // ── Per-passenger breakdown ────────────────────────────────────
        // Build for every passenger index in [0, PassengerCount), not just
        // those that have extras, so all passengers always appear in the list.
        var paxMap = Enumerable
            .Range(0, booking.PassengerCount)
            .Select(idx =>
            {
                var g = extras.Where(e => e.PassengerIndex == idx).ToList();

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

                passengerNames.TryGetValue(idx, out var paxName);

                return new PassengerExtrasResponse
                {
                    PassengerIndex       = idx,
                    PassengerName        = paxName,
                    Baggage              = baggage,
                    Meal                 = meal,
                    Assistance           = assistance,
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
            // Localized city names — frontend picks the right language at render time
            FromAz            = flight?.DepartureAirport?.CityAz ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? string.Empty,
            FromEn            = flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? string.Empty,
            FromRu            = flight?.DepartureAirport?.CityRu ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? string.Empty,
            ToAz              = flight?.ArrivalAirport?.CityAz   ?? flight?.ArrivalAirport?.CityEn   ?? flight?.RouteTo   ?? string.Empty,
            ToEn              = flight?.ArrivalAirport?.CityEn   ?? flight?.RouteTo   ?? string.Empty,
            ToRu              = flight?.ArrivalAirport?.CityRu   ?? flight?.ArrivalAirport?.CityEn   ?? flight?.RouteTo   ?? string.Empty,
            Aircraft          = flight?.Aircraft?.Model      ?? string.Empty,
            CabinClass        = booking.CabinClass.ToString(),
            TripType          = booking.TripType.ToString(),
            DepartureDate     = booking.DepartureDate.ToString("yyyy-MM-dd"),
            ReturnDate        = booking.ReturnDate?.ToString("yyyy-MM-dd"),

            // ── Outbound schedule ─────────────────────────────────────
            DepartureTime   = flight?.DepartureTime.ToString("HH:mm"),
            ArrivalTime     = flight?.ArrivalTime.ToString("HH:mm"),
            // ArrivalDate = FlightDate + DurationMinutes (handles midnight crossings).
            ArrivalDate     = flight is not null
                ? flight.FlightDate
                    .ToDateTime(TimeOnly.MinValue)
                    .AddMinutes(flight.DurationMinutes
                        + (int)flight.DepartureTime.ToTimeSpan().TotalMinutes)
                    .ToString("yyyy-MM-dd")
                : null,
            DurationMinutes = flight?.DurationMinutes ?? 0,
            Stops           = flight?.Stops           ?? 0,

            // ── Outbound timezone IDs ─────────────────────────────────
            DepartureTimeZoneId = flight?.DepartureAirport?.TimeZoneId,
            ArrivalTimeZoneId   = flight?.ArrivalAirport?.TimeZoneId,

            // ── Return-leg schedule (round-trip only) ─────────────────
            ReturnFrom             = flight?.ReturnDepartureAirport?.CityEn
                                     ?? flight?.ArrivalAirport?.CityEn
                                     ?? flight?.RouteTo
                                     ?? string.Empty,
            ReturnTo               = flight?.ReturnArrivalAirport?.CityEn
                                     ?? flight?.DepartureAirport?.CityEn
                                     ?? flight?.RouteFrom
                                     ?? string.Empty,
            // Localized return-leg city names
            ReturnFromAz           = (flight?.ReturnDepartureAirport?.CityAz ?? flight?.ArrivalAirport?.CityAz ?? flight?.ArrivalAirport?.CityEn ?? flight?.RouteTo) ?? string.Empty,
            ReturnFromEn           = (flight?.ReturnDepartureAirport?.CityEn ?? flight?.ArrivalAirport?.CityEn ?? flight?.RouteTo) ?? string.Empty,
            ReturnFromRu           = (flight?.ReturnDepartureAirport?.CityRu ?? flight?.ArrivalAirport?.CityRu ?? flight?.ArrivalAirport?.CityEn ?? flight?.RouteTo) ?? string.Empty,
            ReturnToAz             = (flight?.ReturnArrivalAirport?.CityAz   ?? flight?.DepartureAirport?.CityAz ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom) ?? string.Empty,
            ReturnToEn             = (flight?.ReturnArrivalAirport?.CityEn   ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom) ?? string.Empty,
            ReturnToRu             = (flight?.ReturnArrivalAirport?.CityRu   ?? flight?.DepartureAirport?.CityRu ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom) ?? string.Empty,
            ReturnDepartureTime    = flight?.ReturnDepartureTime?.ToString("HH:mm"),
            ReturnArrivalTime      = flight?.ReturnArrivalTime?.ToString("HH:mm"),
            ReturnArrivalDate      = (flight?.ReturnFlightDate.HasValue == true
                                      && flight.ReturnDepartureTime.HasValue
                                      && flight.ReturnDurationMinutes.HasValue)
                ? flight.ReturnFlightDate.Value
                    .ToDateTime(TimeOnly.MinValue)
                    .AddMinutes(flight.ReturnDurationMinutes.Value
                        + (int)flight.ReturnDepartureTime.Value.ToTimeSpan().TotalMinutes)
                    .ToString("yyyy-MM-dd")
                : null,
            ReturnDurationMinutes  = flight?.ReturnDurationMinutes,

            // ── Return-leg timezone IDs ───────────────────────────────
            ReturnDepartureTimeZoneId = flight?.ReturnDepartureAirport?.TimeZoneId
                                        ?? flight?.ArrivalAirport?.TimeZoneId,
            ReturnArrivalTimeZoneId   = flight?.ReturnArrivalAirport?.TimeZoneId
                                        ?? flight?.DepartureAirport?.TimeZoneId,

            SelectedSeat      = booking.SelectedSeat,
            SelectedSeatType  = booking.SelectedSeatType?.ToString(),
            PassengerExtras   = paxMap,
            Baggage           = legacyBag,
            Meal              = legacyMeal,
            Assistance        = legacyAsst,
            TicketPrice       = booking.TicketPrice,
            SeatExtraTotal    = booking.SeatExtraTotal,
            ExtrasTotal       = extrasTotal,
            GrandTotal        = booking.TicketPrice + booking.SeatExtraTotal + extrasTotal,
            ExchangeRateAZN   = booking.ExchangeRateAZN,
            ExchangeRateEUR   = booking.ExchangeRateEUR,
            CreatedAt         = booking.CreatedAt
        };
    }
}
