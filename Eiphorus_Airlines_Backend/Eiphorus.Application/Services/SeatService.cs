using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Application.Services;

/// <summary>
/// Koltuk haritası servis implementasyonu.
/// </summary>
public class SeatService : ISeatService
{
    private readonly ISeatRepository _seatRepository;
    private readonly ISeatReservationRepository _reservationRepository;
    private readonly ISeatHoldRepository _holdRepository;
    private readonly IFlightRepository _flightRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISeatBroadcaster? _broadcaster;
    private readonly ILogger<SeatService> _logger;

    public SeatService(
        ISeatRepository seatRepository,
        ISeatReservationRepository reservationRepository,
        ISeatHoldRepository holdRepository,
        IFlightRepository flightRepository,
        IUnitOfWork unitOfWork,
        ILogger<SeatService> logger,
        ISeatBroadcaster? broadcaster = null)
    {
        _seatRepository = seatRepository;
        _reservationRepository = reservationRepository;
        _holdRepository = holdRepository;
        _flightRepository = flightRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _broadcaster = broadcaster;
    }

    public async Task<IEnumerable<SeatResponse>> GetSeatsByFlightAsync(
        int flightId,
        string cabinClass,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""),
                ignoreCase: true,
                out var cabin))
            throw new ArgumentException($"Invalid cabin class: {cabinClass}");

        var seats = await _seatRepository.GetSeatsByFlightAndCabinAsync(
            flightId, cabin, cancellationToken);

        return seats.Select(s => s.ToResponse());
    }

    public async Task<IEnumerable<SeatAvailabilityResponse>> GetSeatAvailabilityAsync(
        int flightId,
        string? cabinClass = null,
        CancellationToken cancellationToken = default)
    {
        // Get all seats for the flight
        IEnumerable<Seat> seats;
        
        if (!string.IsNullOrWhiteSpace(cabinClass))
        {
            if (!Enum.TryParse<CabinClass>(
                    cabinClass.Replace(" ", ""),
                    ignoreCase: true,
                    out var cabin))
                throw new ArgumentException($"Invalid cabin class: {cabinClass}");

            seats = await _seatRepository.GetSeatsByFlightAndCabinAsync(
                flightId, cabin, cancellationToken);
        }
        else
        {
            seats = await _seatRepository.GetSeatsByFlightAsync(flightId, cancellationToken);
        }

        // Get all reservations for this flight
        var reservations = await _reservationRepository.GetReservationsByFlightAsync(
            flightId, cancellationToken);

        var reservedSeatIds = reservations.Select(r => r.SeatId).ToHashSet();

        // Map to availability response
        return seats.Select(seat => new SeatAvailabilityResponse
        {
            Id = seat.Id,
            SeatCode = seat.SeatCode,
            Row = seat.Row,
            Letter = seat.Letter,
            CabinClass = seat.CabinClass.ToString(),
            SeatType = seat.SeatType.ToString(),
            Status = seat.Status.ToString(),
            ExtraPrice = seat.ExtraPrice,
            IsAvailable = seat.Status == SeatStatus.Available && !reservedSeatIds.Contains(seat.Id),
            IsReserved = reservedSeatIds.Contains(seat.Id)
        });
    }

    public async Task<SeatReservationResponse> ReserveSeatAsync(
        int flightId,
        int bookingId,
        int seatId,
        string? passengerName = null,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        // ── 1. Load seat ───────────────────────────────────────────────
        var seat = await _seatRepository.GetByIdAsync(seatId, cancellationToken);
        if (seat == null)
            throw new KeyNotFoundException($"Seat {seatId} not found");

        if (seat.FlightId != flightId)
            throw new InvalidOperationException($"Seat {seatId} does not belong to flight {flightId}");

        // ── 2. Load active SeatHold for this seat ──────────────────────
        var hold = await _holdRepository.GetActiveHoldForSeatAsync(
            seatId, flightId, cancellationToken);

        // ── 3. Detailed logging before any rejection ───────────────────
        _logger.LogInformation(
            "[ReserveSeat] FlightId={FlightId} SeatId={SeatId} SeatCode={SeatCode} " +
            "Row={Row} Letter={Letter} CabinClass={CabinClass} Status={Status} " +
            "BookingId={BookingId} UserId={UserId} " +
            "HoldId={HoldId} HoldUser={HoldUserId} HoldExpires={HoldExpires}",
            flightId, seat.Id, seat.SeatCode, seat.Row, seat.Letter,
            seat.CabinClass, seat.Status,
            bookingId, userId ?? "(anonymous)",
            hold?.Id.ToString() ?? "none",
            hold?.UserId        ?? "none",
            hold?.ExpiresAtUtc.ToString("o") ?? "none");

        // ── 4. Availability check ──────────────────────────────────────
        //
        // Allowed states:
        //   • Available  → straightforward, proceed
        //   • Pending    → allowed ONLY if the active hold belongs to the current user
        //
        // Rejected states:
        //   • Pending without a matching user hold → another user holds it
        //   • Reserved / Occupied / any other      → permanently taken
        //
        // ── DIAGNOSTIC: log exact runtime values before every branch ──
        _logger.LogInformation(
            "[ReserveSeat:CHECK] SeatStatus(int)={StatusInt} SeatStatus={Status} " +
            "Pending(int)={PendingInt} Available(int)={AvailableInt} " +
            "Hold={HoldFound} HoldUserId={HoldUser} HoldIsConfirmed={HoldConfirmed} HoldCabinClass={HoldCabin} " +
            "RequestUserId={RequestUser} FlightId={FlightId} SeatId={SeatId} SeatCode={SeatCode} SeatCabinClass={SeatCabin}",
            (int)seat.Status, seat.Status,
            (int)SeatStatus.Pending, (int)SeatStatus.Available,
            hold != null ? "YES" : "NULL",
            hold?.UserId        ?? "(none)",
            hold?.IsConfirmed.ToString() ?? "(none)",
            hold?.CabinClass    ?? "(none)",
            userId ?? "(anonymous)",
            flightId, seat.Id, seat.SeatCode, seat.CabinClass);

        if (seat.Status == SeatStatus.Pending)
        {
            // Require that a valid, non-expired hold exists for this user
            bool ownedByCurrentUser = hold != null
                && !string.IsNullOrEmpty(userId)
                && hold.UserId == userId;

            if (!ownedByCurrentUser)
            {
                _logger.LogWarning(
                    "[ReserveSeat] REJECTED — seat {SeatCode} is Pending but hold belongs " +
                    "to user {HoldUser}, not {RequestUser}",
                    seat.SeatCode,
                    hold?.UserId ?? "(no hold)",
                    userId ?? "(anonymous)");

                throw new InvalidOperationException(
                    $"Seat {seat.SeatCode} is currently held by another user.");
            }

            // Seat is Pending and belongs to this user — proceed to reserve
        }
        else if (seat.Status != SeatStatus.Available)
        {
            _logger.LogWarning(
                "[ReserveSeat] REJECTED — seat {SeatCode} has status {Status}",
                seat.SeatCode, seat.Status);

            throw new InvalidOperationException($"Seat {seat.SeatCode} is not available");
        }

        // ── 5. Guard against duplicate SeatReservation ────────────────
        bool isReserved = await _reservationRepository.IsSeatReservedAsync(
            seatId, flightId, cancellationToken);

        if (isReserved)
        {
            _logger.LogWarning(
                "[ReserveSeat] REJECTED — seat {SeatCode} already has a SeatReservation row",
                seat.SeatCode);
            throw new InvalidOperationException($"Seat {seat.SeatCode} is already reserved");
        }

        // ── 6. Create SeatReservation ─────────────────────────────────
        var reservation = new SeatReservation
        {
            FlightId      = flightId,
            BookingId     = bookingId,
            SeatId        = seatId,
            SeatCode      = seat.SeatCode,
            CabinClass    = seat.CabinClass,
            SeatType      = seat.SeatType,
            SeatPrice     = seat.ExtraPrice,
            PassengerName = passengerName,
            IsConfirmed   = false,
            IsCheckedIn   = false,
            CreatedAt     = DateTime.UtcNow
        };

        await _reservationRepository.AddAsync(reservation, cancellationToken);

        // ── 7. Update Seat.Status → Reserved ──────────────────────────
        seat.Status = SeatStatus.Reserved;
        _seatRepository.Update(seat);

        // ── 8. Confirm (close) the SeatHold if one exists ─────────────
        // Mark IsConfirmed = true so the hold is no longer treated as active.
        // This prevents the cleanup service from re-opening the seat.
        if (hold != null)
        {
            await _holdRepository.ConfirmHoldAsync(hold, cancellationToken);
            _logger.LogInformation(
                "[ReserveSeat] SeatHold {HoldId} confirmed for seat {SeatCode}",
                hold.Id, seat.SeatCode);
        }

        // ── 9. Decrement flight.AvailableSeats ────────────────────────
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight != null)
        {
            flight.AvailableSeats = Math.Max(0, flight.AvailableSeats - 1);
            flight.UpdatedAt      = DateTime.UtcNow;
            _flightRepository.Update(flight);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "[ReserveSeat] SUCCESS — seat {SeatCode} (id={SeatId}) reserved for booking {BookingId}",
            seat.SeatCode, seat.Id, bookingId);

        // ── 10. Broadcast to all connected clients ─────────────────────
        if (_broadcaster != null)
        {
            await _broadcaster.BroadcastSeatStatusAsync(
                flightId,
                seat.CabinClass.ToString(),
                seat.SeatCode,
                "reserved",
                cancellationToken);
        }

        return new SeatReservationResponse
        {
            Id                = reservation.Id,
            FlightId          = reservation.FlightId,
            BookingId         = reservation.BookingId,
            SeatId            = reservation.SeatId,
            SeatCode          = reservation.SeatCode,
            CabinClass        = reservation.CabinClass.ToString(),
            SeatType          = reservation.SeatType.ToString(),
            SeatPrice         = reservation.SeatPrice,
            PassengerName     = reservation.PassengerName,
            PassengerDocument = reservation.PassengerDocument,
            IsConfirmed       = reservation.IsConfirmed,
            IsCheckedIn       = reservation.IsCheckedIn,
            CreatedAt         = reservation.CreatedAt
        };
    }

    public async Task<bool> IsSeatAvailableAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default)
    {
        var seat = await _seatRepository.GetByIdAsync(seatId, cancellationToken);
        
        if (seat == null || seat.FlightId != flightId)
            return false;

        if (seat.Status != SeatStatus.Available)
            return false;

        // Check if already reserved
        bool isReserved = await _reservationRepository.IsSeatReservedAsync(
            seatId, flightId, cancellationToken);

        return !isReserved;
    }
}
