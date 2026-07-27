using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Koltuk haritası servis implementasyonu.
/// </summary>
public class SeatService : ISeatService
{
    private readonly ISeatRepository _seatRepository;
    private readonly ISeatReservationRepository _reservationRepository;
    private readonly IFlightRepository _flightRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SeatService(
        ISeatRepository seatRepository,
        ISeatReservationRepository reservationRepository,
        IFlightRepository flightRepository,
        IUnitOfWork unitOfWork)
    {
        _seatRepository = seatRepository;
        _reservationRepository = reservationRepository;
        _flightRepository = flightRepository;
        _unitOfWork = unitOfWork;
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
        CancellationToken cancellationToken = default)
    {
        // Check if seat exists
        var seat = await _seatRepository.GetByIdAsync(seatId, cancellationToken);
        if (seat == null)
            throw new KeyNotFoundException($"Seat {seatId} not found");

        // Check if seat belongs to the flight
        if (seat.FlightId != flightId)
            throw new InvalidOperationException($"Seat {seatId} does not belong to flight {flightId}");

        // Check if seat is available
        if (seat.Status != SeatStatus.Available)
            throw new InvalidOperationException($"Seat {seat.SeatCode} is not available");

        // Check if seat is already reserved
        bool isReserved = await _reservationRepository.IsSeatReservedAsync(
            seatId, flightId, cancellationToken);

        if (isReserved)
            throw new InvalidOperationException($"Seat {seat.SeatCode} is already reserved");

        // Create reservation
        var reservation = new SeatReservation
        {
            FlightId = flightId,
            BookingId = bookingId,
            SeatId = seatId,
            SeatCode = seat.SeatCode,
            CabinClass = seat.CabinClass,
            SeatType = seat.SeatType,
            SeatPrice = seat.ExtraPrice,
            PassengerName = passengerName,
            IsConfirmed = false,
            IsCheckedIn = false,
            CreatedAt = DateTime.UtcNow
        };

        await _reservationRepository.AddAsync(reservation, cancellationToken);

        // Update seat status
        seat.Status = SeatStatus.Reserved;
        _seatRepository.Update(seat);

        // Update flight available seats
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight != null)
        {
            flight.AvailableSeats = Math.Max(0, flight.AvailableSeats - 1);
            flight.UpdatedAt = DateTime.UtcNow;
            _flightRepository.Update(flight);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Return response
        return new SeatReservationResponse
        {
            Id = reservation.Id,
            FlightId = reservation.FlightId,
            BookingId = reservation.BookingId,
            SeatId = reservation.SeatId,
            SeatCode = reservation.SeatCode,
            CabinClass = reservation.CabinClass.ToString(),
            SeatType = reservation.SeatType.ToString(),
            SeatPrice = reservation.SeatPrice,
            PassengerName = reservation.PassengerName,
            PassengerDocument = reservation.PassengerDocument,
            IsConfirmed = reservation.IsConfirmed,
            IsCheckedIn = reservation.IsCheckedIn,
            CreatedAt = reservation.CreatedAt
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
