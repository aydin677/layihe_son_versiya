using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Helpers;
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
    private readonly ISeatTypePricingRepository _seatTypePricingRepository;
    private readonly IRepository<ExtraOption> _extraOptionRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<BookingExtra> _bookingExtraRepository;
    private readonly IRepository<SeatHold>    _seatHoldRepository;
    private readonly IRepository<PaymentTransaction> _paymentTransactionRepository;
    private readonly ISystemSettingsRepository _systemSettingsRepository;
    private readonly IExchangeRateRepository  _exchangeRateRepository;
    private readonly IUserHiddenBookingRepository _userHiddenBookingRepository;
    private readonly IUnitOfWork              _unitOfWork;
    private readonly ILogger<BookingService>  _logger;

    public BookingService(
        IBookingRepository       bookingRepository,
        IFlightRepository        flightRepository,
        ISeatRepository          seatRepository,
        ISeatTypePricingRepository seatTypePricingRepository,
        IRepository<ExtraOption> extraOptionRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<BookingExtra> bookingExtraRepository,
        IRepository<SeatHold>    seatHoldRepository,
        IRepository<PaymentTransaction> paymentTransactionRepository,
        ISystemSettingsRepository systemSettingsRepository,
        IExchangeRateRepository  exchangeRateRepository,
        IUserHiddenBookingRepository userHiddenBookingRepository,
        IUnitOfWork              unitOfWork,
        ILogger<BookingService>  logger)
    {
        _bookingRepository         = bookingRepository;
        _flightRepository          = flightRepository;
        _seatRepository            = seatRepository;
        _seatTypePricingRepository = seatTypePricingRepository;
        _extraOptionRepository     = extraOptionRepository;
        _seatReservationRepository = seatReservationRepository;
        _bookingExtraRepository    = bookingExtraRepository;
        _seatHoldRepository        = seatHoldRepository;
        _paymentTransactionRepository = paymentTransactionRepository;
        _systemSettingsRepository  = systemSettingsRepository;
        _exchangeRateRepository    = exchangeRateRepository;
        _userHiddenBookingRepository = userHiddenBookingRepository;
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

        // Enforce the new-booking rule on the write path as well as search, so a
        // stale result or a direct API request cannot create a last-minute booking.
        var flightStatus = FlightStatusHelper.ComputeFlightStatus(flight);
        var flightDepartureUtc = flight.FlightDate.ToDateTime(flight.DepartureTime, DateTimeKind.Utc);
        if (flightStatus != FlightStatus.Scheduled ||
            flightDepartureUtc - DateTime.UtcNow < TimeSpan.FromHours(4))
            throw new InvalidOperationException("This flight is no longer available for new booking.");

        if (!Enum.TryParse<CabinClass>(request.CabinClass, ignoreCase: true, out var cabin))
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

        // ── Validate and recalculate seat pricing from database ────────
        decimal calculatedSeatTotal = 0;
        if (!string.IsNullOrWhiteSpace(request.SelectedSeat))
        {
            var seatCodes = request.SelectedSeat
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();

            if (seatCodes.Count > 0)
            {
                // Get seat type pricing from database
                var seatTypePricing = await _seatTypePricingRepository.GetAllAsync(cancellationToken);
                var pricingDict = seatTypePricing.ToDictionary(
                    stp => stp.SeatType.ToString().ToLowerInvariant(),
                    stp => stp.Price
                );

                // Get the actual seats from database to determine their types
                var seats = await _seatRepository.GetSeatsByCodesAsync(
                    flight.Id,
                    cabin,
                    seatCodes,
                    cancellationToken
                );

                foreach (var seat in seats)
                {
                    var seatTypeKey = seat.SeatType.ToString().ToLowerInvariant();
                    if (pricingDict.TryGetValue(seatTypeKey, out var seatPrice))
                    {
                        calculatedSeatTotal += seatPrice;
                    }
                }

                _logger.LogInformation(
                    "[Booking] Seat price validation - Frontend sent: {FrontendTotal}, Backend calculated: {BackendTotal}",
                    request.SeatExtraTotal,
                    calculatedSeatTotal
                );
            }
        }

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

                // Baggage (multiple allowed, quantity supported via repeated IDs)
                foreach (var bagId in (pax.BaggageOptionIds ?? new List<int>()))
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
            SeatExtraTotal   = calculatedSeatTotal,  // Use validated backend calculation
            ExtrasTotal      = extrasTotal,
            GrandTotal       = ticketPrice + calculatedSeatTotal + extrasTotal,
            Status           = BookingStatus.Pending,   // ← always Pending until payment
            CreatedAt        = DateTime.UtcNow,
            ExchangeRateAZN  = exchangeRateAZN,         // ← Immutable snapshot
            ExchangeRateEUR  = exchangeRateEUR,         // ← Immutable snapshot
            // ── Flight snapshot (immutable after booking creation) ─────
            // Snapshot format: "CityAz|CityEn|CityRu|IATA" (e.g. "Bakı|Baku|Баку|GYD") for multi-language support
            FlightNumberSnapshot      = flight.FlightNumber,
            DepartureAirportSnapshot  = flight.DepartureAirport != null 
                ? $"{flight.DepartureAirport.CityAz ?? flight.DepartureAirport.CityEn ?? flight.DepartureAirport.Code}|{flight.DepartureAirport.CityEn ?? flight.DepartureAirport.Code}|{flight.DepartureAirport.CityRu ?? flight.DepartureAirport.CityEn ?? flight.DepartureAirport.Code}|{flight.DepartureAirport.Code}"
                : null,
            ArrivalAirportSnapshot    = flight.ArrivalAirport != null
                ? $"{flight.ArrivalAirport.CityAz ?? flight.ArrivalAirport.CityEn ?? flight.ArrivalAirport.Code}|{flight.ArrivalAirport.CityEn ?? flight.ArrivalAirport.Code}|{flight.ArrivalAirport.CityRu ?? flight.ArrivalAirport.CityEn ?? flight.ArrivalAirport.Code}|{flight.ArrivalAirport.Code}"
                : null,
            AircraftModelSnapshot     = flight.Aircraft?.Model,
            // ── Policy snapshot (immutable after booking creation) ─────
            PolicyRefundOver7Days = systemSettings.RefundOver7Days,
            PolicyRefund24hTo7d = systemSettings.Refund24hTo7d,
            PolicyRefund3hTo24h = systemSettings.Refund3hTo24h,
            // NOTE: Cancellation settings removed - now using fixed rules
            PolicyAcceptedAt = DateTime.UtcNow,
            Extras           = extraRows
        };

        // ── Create passenger records ───────────────────────────────────
        if (request.Passengers != null && request.Passengers.Count > 0)
        {
            foreach (var paxRequest in request.Passengers)
            {
                // Validate passenger index
                if (paxRequest.PassengerIndex < 0 || paxRequest.PassengerIndex >= request.PassengerCount)
                {
                    _logger.LogWarning(
                        "[Booking] Skipping passenger with invalid index {Index} (PassengerCount={Count})",
                        paxRequest.PassengerIndex,
                        request.PassengerCount
                    );
                    continue;
                }

                // Parse dates
                DateOnly? dob = null;
                if (!string.IsNullOrWhiteSpace(paxRequest.DateOfBirth))
                {
                    if (DateOnly.TryParse(paxRequest.DateOfBirth, out var parsed))
                        dob = parsed;
                }

                DateOnly? docExpiry = null;
                if (!string.IsNullOrWhiteSpace(paxRequest.DocumentExpiryDate))
                {
                    if (DateOnly.TryParse(paxRequest.DocumentExpiryDate, out var parsed))
                        docExpiry = parsed;
                }

                var passenger = new Passenger
                {
                    PassengerIndex = paxRequest.PassengerIndex,
                    FirstName = paxRequest.FirstName,
                    LastName = paxRequest.LastName,
                    DateOfBirth = dob,
                    Gender = paxRequest.Gender,
                    Nationality = paxRequest.Nationality,
                    DocumentType = paxRequest.DocumentType,
                    DocumentSubtype = paxRequest.DocumentSubtype,
                    FinCode = paxRequest.FinCode,
                    SerialNumber = paxRequest.SerialNumber,
                    DocumentNumber = paxRequest.DocumentNumber,
                    DocumentExpiryDate = docExpiry,
                    PhoneCountryCode = paxRequest.PhoneCountryCode,
                    PhonePrefix = paxRequest.PhonePrefix,
                    PhoneNumber = paxRequest.PhoneNumber,
                    IsMinor = paxRequest.IsMinor,
                    CreatedAt = DateTime.UtcNow
                };

                booking.Passengers.Add(passenger);
            }
        }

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
        
        // Filter out bookings that the user has hidden from their view
        // This is fail-safe: if UserHiddenBookings table doesn't exist yet (migration not run),
        // we simply don't filter and return all bookings
        try
        {
            var hiddenBookingIds = await _userHiddenBookingRepository.GetHiddenBookingIdsForUserAsync(userId, cancellationToken);
            var hiddenIdsSet = hiddenBookingIds.ToHashSet();
            bookings = bookings.Where(b => !hiddenIdsSet.Contains(b.Id));
        }
        catch (Exception)
        {
            // If UserHiddenBookings table doesn't exist yet, skip filtering
            // This allows the endpoint to work before the migration is run
        }
        
        var bookingsList = bookings.ToList();
        var responses = new List<BookingResponse>();

        // Calculate refund amount for each cancelled booking
        foreach (var booking in bookingsList)
        {
            var response = BuildResponse(booking, booking.Flight);
            
            // Calculate refund amount for cancelled bookings
            if (booking.Status == BookingStatus.Cancelled)
            {
                var refundTransactions = await _paymentTransactionRepository
                    .FindAsync(
                        t => t.BookingId == booking.Id 
                          && t.TransactionType == PaymentTransactionType.Refund 
                          && t.Status == PaymentTransactionStatus.Succeeded,
                        cancellationToken);
                    
                var totalRefund = refundTransactions.Sum(t => t.AmountCents / 100m); // Convert cents to dollars
                    
                response.RefundAmount = totalRefund;
            }
            
            responses.Add(response);
        }

        return responses;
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

        // Load flight to check its status (skip if FlightId is null - flight was deleted)
        if (booking.Flight == null && booking.FlightId.HasValue)
        {
            booking.Flight = await _flightRepository.GetByIdAsync(booking.FlightId.Value, cancellationToken);
        }

        var flightStatus = booking.Flight is null
            ? FlightStatus.Completed
            : FlightStatusHelper.ComputeFlightStatus(booking.Flight);

        // USER RULE: cancellation is allowed only while the flight is scheduled.
        if (flightStatus == FlightStatus.Departed)
        {
            throw new InvalidOperationException("Cannot cancel reservation - flight has already departed.");
        }

        if (flightStatus == FlightStatus.Completed)
        {
            throw new InvalidOperationException("Cannot cancel reservation - flight has been completed.");
        }

        // USER RULE: Can only cancel Scheduled flights
        if (flightStatus != FlightStatus.Scheduled)
        {
            throw new InvalidOperationException($"Cannot cancel reservation - flight status is {booking.Flight?.Status}.");
        }

        // FIXED RULE A: Cannot cancel after check-in (permanent fixed business rule)
        if (BookingCheckInHelper.IsCompleted(booking))
        {
            throw new InvalidOperationException(
                "Cancellation is not allowed after online check-in has been completed.");
        }

        // Check time-based cancellation eligibility (uses current policy for pending, snapshot for checked-in)
        var eligibility = await ComputeCancellationEligibilityAsync(booking, cancellationToken);
        if (!eligibility.CanCancel)
        {
            throw new InvalidOperationException(
                eligibility.ReasonKey == "cancel_reason_after_checkin"
                    ? "Cancellation is not allowed after online check-in has been completed."
                    : "Cancellation is not allowed at this time.");
        }

        // 1. Release seats using SeatReservations (which have CabinClass)
        // This ensures we release the correct seats even if seat codes duplicate across cabins
        if (booking.SeatReservations?.Any() == true)
        {
            _logger.LogInformation(
                "CancelBookingAsync: Booking {BookingRef} has {Count} SeatReservations to release",
                bookingReference, booking.SeatReservations.Count);

            foreach (var seatReservation in booking.SeatReservations.ToList())
            {
                // Skip if flight was deleted
                if (!booking.FlightId.HasValue)
                {
                    _seatReservationRepository.Remove(seatReservation);
                    continue;
                }
                
                // Get the actual Seat entity and mark it Available
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId.Value,
                    seatReservation.CabinClass,
                    seatReservation.SeatCode,
                    cancellationToken);
                    
                if (seat is not null)
                {
                    _logger.LogInformation(
                        "CancelBookingAsync: Found seat {SeatCode} (ID: {SeatId}, Current Status: {CurrentStatus}) - setting to Available",
                        seat.SeatCode, seat.Id, seat.Status);
                        
                    seat.Status = SeatStatus.Available;
                    _seatRepository.Update(seat);
                    
                    _logger.LogInformation(
                        "CancelBookingAsync: Seat {SeatCode} (ID: {SeatId}) updated to Available via repository",
                        seat.SeatCode, seat.Id);
                }
                else
                {
                    _logger.LogWarning(
                        "CancelBookingAsync: Could not find seat {SeatCode} in {CabinClass} for flight {FlightId} during cancellation of {BookingRef}",
                        seatReservation.SeatCode, seatReservation.CabinClass, booking.FlightId.GetValueOrDefault(), bookingReference);
                }

                // Remove the SeatReservation record
                _seatReservationRepository.Remove(seatReservation);
                _logger.LogInformation(
                    "CancelBookingAsync: Removed SeatReservation ID: {ReservationId} for seat {SeatCode}",
                    seatReservation.Id, seatReservation.SeatCode);
            }
            
            // Clear the collection to prevent EF Core from processing already-removed entities
            booking.SeatReservations.Clear();
        }
        else if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
        {
            // FALLBACK: If SeatReservations is empty (shouldn't happen), try using SelectedSeat
            // This won't work correctly if seat codes duplicate across cabins!
            _logger.LogWarning(
                "CancelBookingAsync: Booking {BookingRef} has no SeatReservations but has SelectedSeat='{SelectedSeat}'. Using fallback logic.",
                bookingReference, booking.SelectedSeat);
                
            foreach (var code in booking.SelectedSeat.Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // Skip if flight was deleted
                if (!booking.FlightId.HasValue) continue;
                
                // Try to find the seat - this is ambiguous if the same code exists in multiple cabins
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
                if (seat is not null)
                {
                    _logger.LogWarning(
                        "CancelBookingAsync: Fallback - Found seat {SeatCode} (ID: {SeatId}, Current Status: {CurrentStatus}), setting to Available",
                        seat.SeatCode, seat.Id, seat.Status);
                        
                    seat.Status = SeatStatus.Available;
                    _seatRepository.Update(seat);
                }
            }
        }
        else
        {
            _logger.LogWarning(
                "CancelBookingAsync: Booking {BookingRef} has NO SeatReservations and NO SelectedSeat!",
                bookingReference);
        }

        // 2. Mark booking as cancelled
        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;
        _bookingRepository.Update(booking);

        // 3. Create refund transaction if eligible
        if (eligibility.RefundPercent > 0)
        {
            var refundAmountCents = (long)(eligibility.RefundAmount * 100); // Convert to cents

            var refundTransaction = new PaymentTransaction
            {
                BookingId = booking.Id,
                TransactionType = PaymentTransactionType.Refund,
                PaymentIntentId = $"refund_{booking.BookingReference}_{DateTime.UtcNow.Ticks}",
                TransactionId = $"txn_refund_{booking.BookingReference}_{DateTime.UtcNow.Ticks}",
                AmountCents = refundAmountCents,
                Currency = "usd",
                Status = PaymentTransactionStatus.Succeeded,
                CreatedAt = DateTime.UtcNow
            };

            await _paymentTransactionRepository.AddAsync(refundTransaction, cancellationToken);
            
            _logger.LogInformation(
                "CancelBookingAsync: Created refund transaction for booking {BookingRef}: {RefundAmount} USD ({RefundPercent}%)",
                bookingReference, eligibility.RefundAmount, eligibility.RefundPercent);
        }
        
        _logger.LogInformation(
            "CancelBookingAsync: Marked booking {BookingRef} as Cancelled. Calling SaveChangesAsync...",
            bookingReference);

        // 4. Save all changes in a single transaction
        var changeCount = await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        _logger.LogInformation(
            "CancelBookingAsync: SaveChangesAsync completed with {ChangeCount} entities saved. Booking {BookingRef} cancellation complete.",
            changeCount, bookingReference);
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
        // Load flight if not already loaded (skip if FlightId is null - flight was deleted)
        if (booking.Flight == null && booking.FlightId.HasValue)
        {
            booking.Flight = await _flightRepository.GetByIdAsync(booking.FlightId.Value, cancellationToken);
        }

        var flightStatus = booking.Flight is null
            ? FlightStatus.Completed
            : FlightStatusHelper.ComputeFlightStatus(booking.Flight);

        // USER RULE: Cannot cancel if flight is InProgress or Completed
        if (flightStatus == FlightStatus.Departed)
        {
            return new CancellationEligibilityResponse
            {
                CanCancel             = false,
                RefundPercent         = 0,
                RefundAmount          = 0,
                ReasonKey             = "cancel_reason_departed",
                DepartureUtc          = DateTime.MinValue,
                HoursUntilDeparture   = double.NegativeInfinity
            };
        }

        if (flightStatus == FlightStatus.Completed)
        {
            return new CancellationEligibilityResponse
            {
                CanCancel             = false,
                RefundPercent         = 0,
                RefundAmount          = 0,
                ReasonKey             = "cancel_reason_completed",
                DepartureUtc          = DateTime.MinValue,
                HoursUntilDeparture   = double.NegativeInfinity
            };
        }

        if (flightStatus != FlightStatus.Scheduled)
        {
            return new CancellationEligibilityResponse
            {
                CanCancel = false,
                RefundPercent = 0,
                RefundAmount = 0,
                ReasonKey = "cancel_reason_flight_not_scheduled",
                DepartureUtc = DateTime.MinValue,
                HoursUntilDeparture = double.NegativeInfinity
            };
        }

        // FIXED RULE A: After check-in - user can NEVER cancel (permanent fixed business rule)
        if (BookingCheckInHelper.IsCompleted(booking))
        {
            return new CancellationEligibilityResponse
            {
                CanCancel             = false,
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
            departureUtc = FlightStatusHelper.GetOutboundDepartureUtc(booking.Flight);
        }
        else
        {
            // Fallback: use stored DepartureDate at midnight UTC
            departureUtc = booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var now          = DateTime.UtcNow;
        var hoursLeft    = (departureUtc - now).TotalHours;
        // IMPORTANT: Refund must be based on TOTAL PAID (ticket + seats + extras), not just ticket price
        var totalPaid    = booking.GrandTotal;

        bool   canCancel;
        int    refundPercent;
        string reasonKey;

        // FIXED RULE B: For PENDING/CONFIRMED bookings - user can cancel only if 3+ hours remain (permanent fixed business rule)
        if (hoursLeft < 0)
        {
            // Flight already departed
            canCancel     = false;
            refundPercent = 0;
            reasonKey     = "cancel_reason_departed";
        }
        else if (hoursLeft < 3)
        {
            // Less than 3 hours: FIXED RULE - not allowed
            canCancel     = false;
            refundPercent = 0;
            reasonKey     = "cancel_reason_under_3h";
        }
        else if (hoursLeft < 24)
        {
            // Refund policy is the immutable snapshot accepted at reservation creation.
            canCancel     = true;
            refundPercent = booking.PolicyRefund3hTo24h ?? 0;
            reasonKey     = "cancel_reason_3h_24h";
        }
        else if (hoursLeft < 24 * 7)
        {
            // Refund policy is the immutable snapshot accepted at reservation creation.
            canCancel     = true;
            refundPercent = booking.PolicyRefund24hTo7d ?? 0;
            reasonKey     = "cancel_reason_24h_7d";
        }
        else
        {
            // Refund policy is the immutable snapshot accepted at reservation creation.
            canCancel     = true;
            refundPercent = booking.PolicyRefundOver7Days ?? 0;
            reasonKey     = "cancel_reason_over_7d";
        }

        return new CancellationEligibilityResponse
        {
            CanCancel           = canCancel,
            RefundPercent       = refundPercent,
            // Calculate refund from total paid (ticket + seats + extras)
            RefundAmount        = canCancel ? Math.Round(totalPaid * refundPercent / 100m, 2) : 0m,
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
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat) && booking.FlightId.HasValue)
        {
            var seatCodes = booking.SelectedSeat.Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var code in seatCodes)
            {
                // Get the seat ID first
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
                
                if (seat is not null)
                {
                    // Find any holds for this specific seat on this flight
                    var holds = (await _seatHoldRepository.GetAllAsync(cancellationToken))
                        .Where(h => h.FlightId == booking.FlightId.Value && h.SeatId == seat.Id)
                        .ToList();
                    
                    foreach (var hold in holds)
                    {
                        _seatHoldRepository.Remove(hold);
                    }
                }
            }
        }

        // 2. Release Seats (mark as Available)
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat) && booking.FlightId.HasValue)
        {
            foreach (var code in booking.SelectedSeat.Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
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

    /// <summary>
    /// Hides a cancelled booking from the user's My Account view.
    /// The booking remains in the database and visible to admins.
    /// Only the booking owner can hide their own cancelled bookings.
    /// </summary>
    public async Task HideBookingAsync(
        string            bookingReference,
        string            userId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        // Security: User can only hide their own bookings
        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("You can only hide your own bookings.");

        if (booking.Flight is null && booking.FlightId.HasValue)
            booking.Flight = await _flightRepository.GetByIdAsync(booking.FlightId.Value, cancellationToken);

        var flightStatus = booking.Flight is null
            ? FlightStatus.Completed
            : FlightStatusHelper.ComputeFlightStatus(booking.Flight);

        // Completed-flight reservations use the same existing hide behavior.
        if (booking.Status != BookingStatus.Cancelled && flightStatus != FlightStatus.Completed)
            throw new InvalidOperationException(
                "Only cancelled bookings or reservations for completed flights can be hidden from your view.");

        // Try to use UserHiddenBookings table if it exists (after migration)
        // If table doesn't exist, fail gracefully - the feature will activate after migration
        try
        {
            // Check if already hidden
            var isAlreadyHidden = await _userHiddenBookingRepository.IsBookingHiddenAsync(userId, booking.Id, cancellationToken);
            if (isAlreadyHidden)
            {
                // Already hidden, nothing to do - return success
                return;
            }

            // Create hidden booking record
            var hiddenBooking = new UserHiddenBooking
            {
                UserId = userId,
                BookingId = booking.Id,
                HiddenAt = DateTime.UtcNow
            };

            await _userHiddenBookingRepository.AddAsync(hiddenBooking, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // If UserHiddenBookings table doesn't exist yet (migration not run),
            // log the error and return success anyway
            // The feature will work after the migration is applied
            _logger.LogWarning(ex, 
                "HideBookingAsync: UserHiddenBookings table may not exist yet. " +
                "Booking {BookingRef} hide request accepted but not persisted. " +
                "Run database migration to enable this feature.", 
                bookingReference);
            
            // Return success - the UI will hide the booking client-side
            // After migration, it will persist properly
        }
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

        if (BookingCheckInHelper.IsCompleted(booking))
            throw new InvalidOperationException("Booking is already checked in.");

        if (booking.Status != BookingStatus.Confirmed)
            throw new InvalidOperationException(
                $"Only Confirmed bookings can be checked in. Current status: {booking.Status}.");

        // ── Snapshot current reservation rules at check-in time ────────────────
        // This ensures that checked-in reservations preserve the refund rules that were
        // active when they checked in, protecting them from future admin changes.
        // NOTE: Cancellation rules are now fixed (no cancellation after check-in).
        var effectiveFlightStatus = booking.Flight is null
            ? FlightStatus.Completed
            : FlightStatusHelper.ComputeFlightStatus(booking.Flight);
        var departureUtc = booking.Flight is not null
            ? FlightStatusHelper.GetOutboundDepartureUtc(booking.Flight)
            : booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        if (effectiveFlightStatus != FlightStatus.Scheduled ||
            departureUtc - DateTime.UtcNow < TimeSpan.FromHours(1))
            throw new InvalidOperationException("Online check-in is available only for scheduled flights at least one hour before departure.");

        // The accepted policy was captured at creation. Do not overwrite it here.
        // Keep the reservation status unchanged; SeatReservation.IsCheckedIn is the
        // separate persisted check-in state.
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

        // Fallback: if SeatReservations were deleted (e.g. cancelled booking),
        // use the Passengers table which is preserved independently.
        if (booking.Passengers?.Any() == true)
        {
            foreach (var p in booking.Passengers)
            {
                if (!passengerNames.ContainsKey(p.PassengerIndex) &&
                    (!string.IsNullOrWhiteSpace(p.FirstName) || !string.IsNullOrWhiteSpace(p.LastName)))
                {
                    passengerNames[p.PassengerIndex] =
                        $"{p.FirstName} {p.LastName}".Trim();
                }
            }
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

        // ── Calculate return flight city names (for round-trip) ───────
        // When flight is null (hard-deleted), use snapshot in reverse for return leg
        string? returnFrom, returnTo;
        string? returnFromAz, returnFromEn, returnFromRu;
        string? returnToAz, returnToEn, returnToRu;

        // Helper to parse snapshot format "CityAz|CityEn|CityRu|IATA" -> (cityAz, cityEn, cityRu, iata)
        static (string cityAz, string cityEn, string cityRu, string iata) ParseSnapshot(string? snapshot)
        {
            if (string.IsNullOrWhiteSpace(snapshot))
                return (string.Empty, string.Empty, string.Empty, string.Empty);
            var parts = snapshot.Split('|');
            if (parts.Length == 4)
                return (parts[0], parts[1], parts[2], parts[3]);
            if (parts.Length == 2)
                // Fallback: old format "CityEn|IATA"
                return (parts[0], parts[0], parts[0], parts[1]);
            // Fallback: very old format (just IATA code)
            return (snapshot, snapshot, snapshot, snapshot);
        }

        // Parse outbound snapshot for hard-delete scenario
        var (depCityAz, depCityEn, depCityRu, depIata) = ParseSnapshot(booking.DepartureAirportSnapshot);
        var (arrCityAz, arrCityEn, arrCityRu, arrIata) = ParseSnapshot(booking.ArrivalAirportSnapshot);

        if (flight is not null)
        {
            // Flight exists: use actual return airports or fallback to outbound in reverse
            // ReturnFrom/ReturnTo should be IATA codes (Code field)
            returnFrom   = flight.ReturnDepartureAirport?.Code
                        ?? flight.ArrivalAirport?.Code
                        ?? flight.RouteTo
                        ?? string.Empty;
            returnTo     = flight.ReturnArrivalAirport?.Code
                        ?? flight.DepartureAirport?.Code
                        ?? flight.RouteFrom
                        ?? string.Empty;
            // City names for display
            returnFromAz = flight.ReturnDepartureAirport?.CityAz ?? flight.ArrivalAirport?.CityAz ?? flight.ArrivalAirport?.CityEn ?? flight.RouteTo ?? string.Empty;
            returnFromEn = flight.ReturnDepartureAirport?.CityEn ?? flight.ArrivalAirport?.CityEn ?? flight.RouteTo ?? string.Empty;
            returnFromRu = flight.ReturnDepartureAirport?.CityRu ?? flight.ArrivalAirport?.CityRu ?? flight.ArrivalAirport?.CityEn ?? flight.RouteTo ?? string.Empty;
            returnToAz   = flight.ReturnArrivalAirport?.CityAz   ?? flight.DepartureAirport?.CityAz ?? flight.DepartureAirport?.CityEn ?? flight.RouteFrom ?? string.Empty;
            returnToEn   = flight.ReturnArrivalAirport?.CityEn   ?? flight.DepartureAirport?.CityEn ?? flight.RouteFrom ?? string.Empty;
            returnToRu   = flight.ReturnArrivalAirport?.CityRu   ?? flight.DepartureAirport?.CityRu ?? flight.DepartureAirport?.CityEn ?? flight.RouteFrom ?? string.Empty;
        }
        else if (!string.IsNullOrWhiteSpace(booking.ArrivalAirportSnapshot) &&
                 !string.IsNullOrWhiteSpace(booking.DepartureAirportSnapshot))
        {
            // Flight hard-deleted: use parsed values from snapshot
            // Return departure = outbound arrival, return arrival = outbound departure
            returnFrom   = arrIata;   // IATA code
            returnTo     = depIata;   // IATA code
            // For city names, use parsed multi-language city from snapshot
            returnFromAz = arrCityAz;
            returnFromEn = arrCityEn;
            returnFromRu = arrCityRu;
            returnToAz   = depCityAz;
            returnToEn   = depCityEn;
            returnToRu   = depCityRu;
        }
        else
        {
            // No data available
            returnFrom = returnTo = string.Empty;
            returnFromAz = returnFromEn = returnFromRu = string.Empty;
            returnToAz = returnToEn = returnToRu = string.Empty;
        }

        return new BookingResponse
        {
            Id                = booking.Id,
            BookingReference  = booking.BookingReference,
            Status            = booking.Status.ToString(),
            FlightId          = booking.FlightId,
            FlightStatus      = flight is null
                ? string.Empty
                : FlightStatusHelper.ComputeFlightStatus(flight).ToString(),
            CheckInStatus     = BookingCheckInHelper.GetDisplayStatus(booking),
            PassengerFullName = booking.User is not null
                ? $"{booking.User.FirstName} {booking.User.LastName}"
                : string.Empty,
            PassengerCount    = booking.PassengerCount,
            Airline           = flight?.Airline      ?? string.Empty,
            FlightNumber      = flight?.FlightNumber ?? booking.FlightNumberSnapshot ?? string.Empty,
            From              = flight?.DepartureAirport?.Code ?? flight?.RouteFrom ?? depIata,
            To                = flight?.ArrivalAirport?.Code  ?? flight?.RouteTo   ?? arrIata,
            // Localized city names — frontend picks the right language at render time
            FromAz            = flight?.DepartureAirport?.CityAz ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? depCityAz,
            FromEn            = flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? depCityEn,
            FromRu            = flight?.DepartureAirport?.CityRu ?? flight?.DepartureAirport?.CityEn ?? flight?.RouteFrom ?? depCityRu,
            ToAz              = flight?.ArrivalAirport?.CityAz   ?? flight?.ArrivalAirport?.CityEn   ?? flight?.RouteTo   ?? arrCityAz,
            ToEn              = flight?.ArrivalAirport?.CityEn   ?? flight?.RouteTo   ?? arrCityEn,
            ToRu              = flight?.ArrivalAirport?.CityRu   ?? flight?.ArrivalAirport?.CityEn   ?? flight?.RouteTo   ?? arrCityRu,
            Aircraft          = flight?.Aircraft?.Model      ?? booking.AircraftModelSnapshot ?? string.Empty,
            CabinClass        = booking.CabinClass.ToString(),
            TripType          = booking.TripType.ToString(),
            DepartureDate     = booking.DepartureDate.ToString("yyyy-MM-dd"),
            ReturnDate        = booking.ReturnDate?.ToString("yyyy-MM-dd"),

            // ── Outbound schedule ─────────────────────────────────────
            DepartureTime   = flight?.DepartureTime.ToString("HH:mm"),
            DepartureUtc    = flight is null ? null : FlightStatusHelper.GetOutboundDepartureUtc(flight),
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
            ReturnFrom             = returnFrom,
            ReturnTo               = returnTo,
            ReturnFromAz           = returnFromAz,
            ReturnFromEn           = returnFromEn,
            ReturnFromRu           = returnFromRu,
            ReturnToAz             = returnToAz,
            ReturnToEn             = returnToEn,
            ReturnToRu             = returnToRu,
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
            RefundAmount      = 0, // Will be calculated separately when needed (see GetUserBookingsAsync)
            ExchangeRateAZN   = booking.ExchangeRateAZN,
            ExchangeRateEUR   = booking.ExchangeRateEUR,
            CreatedAt         = booking.CreatedAt
        };
    }
}
