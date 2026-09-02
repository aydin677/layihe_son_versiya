using Eiphorus.Application.DTOs.Admin;
using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Helpers;
using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Application.Services;

/// <summary>
/// Admin panel service implementation.
/// Provides statistics and data access for administrators.
/// </summary>
public class AdminService : IAdminService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IBookingRepository _bookingRepository;
    private readonly IFlightRepository _flightRepository;
    private readonly IRepository<PaymentTransaction> _paymentTransactionRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<Aircraft> _aircraftRepository;
    private readonly IRepository<AircraftCabin> _aircraftCabinRepository;
    private readonly IRepository<Airport> _airportRepository;
    private readonly ISystemSettingsRepository _systemSettingsRepository;
    private readonly ISeatRepository _seatRepository;
    private readonly IRepository<CabinPassengerReservation> _cabinPassengerReservationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AdminService(
        UserManager<AppUser> userManager,
        IBookingRepository bookingRepository,
        IFlightRepository flightRepository,
        IRepository<PaymentTransaction> paymentTransactionRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<Aircraft> aircraftRepository,
        IRepository<AircraftCabin> aircraftCabinRepository,
        IRepository<Airport> airportRepository,
        ISystemSettingsRepository systemSettingsRepository,
        ISeatRepository seatRepository,
        IRepository<CabinPassengerReservation> cabinPassengerReservationRepository,
        IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _bookingRepository = bookingRepository;
        _flightRepository = flightRepository;
        _paymentTransactionRepository = paymentTransactionRepository;
        _seatReservationRepository = seatReservationRepository;
        _aircraftRepository = aircraftRepository;
        _aircraftCabinRepository = aircraftCabinRepository;
        _airportRepository = airportRepository;
        _systemSettingsRepository = systemSettingsRepository;
        _seatRepository = seatRepository;
        _cabinPassengerReservationRepository = cabinPassengerReservationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Gets dashboard statistics from the database.
    /// </summary>
    public async Task<AdminDashboardStatsResponse> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default)
    {
        // Count total users (exclude admin account)
        var totalUsers = await _userManager.Users
            .Where(u => u.ParticipantNumber != "EP-11111111" && u.Email != "eiphorus.airlines@gmail.com")
            .CountAsync(cancellationToken);

        // Count total flights
        var totalFlights = await _flightRepository.GetAllAsync(cancellationToken)
            .ContinueWith(t => t.Result.Count(), cancellationToken);

        // Count total airports
        var totalAirports = await _airportRepository.GetAllAsync(cancellationToken)
            .ContinueWith(t => t.Result.Count(), cancellationToken);

        // Count total aircrafts
        var totalAircrafts = await _aircraftRepository.GetAllAsync(cancellationToken)
            .ContinueWith(t => t.Result.Count(), cancellationToken);

        // Get all bookings
        var allBookings = await _bookingRepository.GetAllAsync(cancellationToken);
        var totalBookings = allBookings.Count();

        // Calculate net revenue from PaymentTransactions
        // Net Revenue = Sum(Succeeded Payments) - Sum(Succeeded Refunds)
        var allTransactions = await _paymentTransactionRepository.GetAllAsync(cancellationToken);
        
        var succeededPayments = allTransactions
            .Where(t => t.Status == PaymentTransactionStatus.Succeeded && 
                       t.TransactionType == PaymentTransactionType.Payment)
            .Sum(t => t.AmountCents);
        
        var succeededRefunds = allTransactions
            .Where(t => t.Status == PaymentTransactionStatus.Succeeded && 
                       t.TransactionType == PaymentTransactionType.Refund)
            .Sum(t => t.AmountCents);
        
        // Convert from cents to dollars
        var totalRevenue = (succeededPayments - succeededRefunds) / 100.0m;

        return new AdminDashboardStatsResponse
        {
            TotalUsers = totalUsers,
            TotalFlights = totalFlights,
            TotalAirports = totalAirports,
            TotalAircrafts = totalAircrafts,
            TotalBookings = totalBookings,
            TotalRevenue = totalRevenue
        };
    }

    /// <summary>
    /// Gets all bookings for the admin panel bookings table.
    /// Returns bookings sorted by CreatedAt descending (newest first).
    /// </summary>
    public async Task<List<AdminBookingListItemResponse>> GetAllBookingsAsync(
        CancellationToken cancellationToken = default)
    {
        // Get all bookings with related entities (Flight, User, SeatReservations)
        var bookings = await _bookingRepository.GetAllWithDetailsAsync(cancellationToken);

        var result = new List<AdminBookingListItemResponse>();

        foreach (var booking in bookings)
        {
            // Get owner full name
            string ownerFullName = "-";
            
            if (!string.IsNullOrEmpty(booking.UserId) && booking.User != null)
            {
                ownerFullName = $"{booking.User.FirstName} {booking.User.LastName}";
            }
            else if (booking.SeatReservations != null && booking.SeatReservations.Any())
            {
                // Fallback: use passenger name from first seat reservation
                var firstReservation = booking.SeatReservations.FirstOrDefault();
                if (firstReservation != null && !string.IsNullOrEmpty(firstReservation.PassengerName))
                {
                    ownerFullName = firstReservation.PassengerName;
                }
            }

            // Get flight number from navigation property or snapshot
            string flightNumber = booking.Flight?.FlightNumber 
                               ?? booking.FlightNumberSnapshot 
                               ?? "-";

            // Get flight status from navigation property or snapshot
            // If flight was cancelled before hard-delete, show "Cancelled"
            string flightStatus;
            if (booking.Flight is not null)
            {
                flightStatus = FlightStatusHelper.ComputeFlightStatus(booking.Flight).ToString();
            }
            else if (booking.FlightNumberSnapshot is not null)
            {
                // Flight was hard-deleted; assume it was cancelled before deletion
                flightStatus = "Cancelled";
            }
            else
            {
                flightStatus = string.Empty;
            }

            result.Add(new AdminBookingListItemResponse
            {
                BookingReference = booking.BookingReference,
                OwnerFullName = ownerFullName,
                PassengerCount = booking.PassengerCount,
                FlightNumber = flightNumber,
                Status = booking.Status.ToString(),
                ReservationStatus = BookingCheckInHelper.GetReservationStatus(booking).ToString(),
                FlightStatus = flightStatus,
                CheckInStatus = BookingCheckInHelper.GetDisplayStatus(booking),
                CreatedAt = booking.CreatedAt
            });
        }

        return result;
    }

    /// <summary>
    /// Gets detailed information about a specific booking for the admin panel details modal.
    /// </summary>
    public async Task<AdminBookingDetailResponse?> GetBookingDetailAsync(
        string bookingReference,
        CancellationToken cancellationToken = default)
    {
        // Get the reservation with its persisted passenger selections.
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken);

        if (booking == null)
            return null;

        // Get payment transaction information
        var allTransactions = await _paymentTransactionRepository.GetAllAsync(cancellationToken);
        var payments = allTransactions
            .Where(pt => pt.BookingId == booking.Id && pt.TransactionType == PaymentTransactionType.Payment)
            .OrderByDescending(pt => pt.CreatedAt)
            .ToList();

        var refunds = allTransactions
            .Where(pt => pt.BookingId == booking.Id && pt.TransactionType == PaymentTransactionType.Refund)
            .OrderByDescending(pt => pt.CreatedAt)
            .ToList();

        var latestPayment = payments.FirstOrDefault();
        var totalRefundAmount = refunds
            .Where(r => r.Status == PaymentTransactionStatus.Succeeded)
            .Sum(r => r.AmountCents) / 100.0m;

        // Get check-in time from seat reservations
        // Note: SeatReservation only has IsCheckedIn boolean, not timestamp
        // Use UpdatedAt from booking if status is CheckedIn for approximate check-in time
        DateTime? checkInTime = BookingCheckInHelper.IsCompleted(booking)
            ? booking.UpdatedAt 
            : null;

        // Determine cancellation time
        DateTime? cancellationTime = booking.Status == BookingStatus.Cancelled 
            ? booking.UpdatedAt 
            : null;

        // Get selected extras
        var selectedExtras = booking.Extras?
            .Select(e => e.ExtraOption?.Title ?? "Unknown")
            .ToList() ?? new List<string>();

        // Seat codes are persisted in checkout passenger order. Use that order
        // to associate each SeatReservation with its passenger index.
        var seatCodes = (booking.SelectedSeat ?? string.Empty)
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var seatReservationsByCode = (booking.SeatReservations ?? new List<SeatReservation>())
            .GroupBy(sr => sr.SeatCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        // Determine owner passenger index by matching user profile name with passenger names
        int? ownerPassengerIndex = null;
        if (!string.IsNullOrEmpty(booking.UserId))
        {
            var user = booking.User ?? await _userManager.FindByIdAsync(booking.UserId);
            if (user != null)
            {
                var userFullName = $"{user.FirstName} {user.LastName}".Trim();
                
                // Check seat reservations for matching passenger name
                for (int i = 0; i < seatCodes.Length && i < booking.PassengerCount; i++)
                {
                    var seatCode = seatCodes[i];
                    if (seatReservationsByCode.TryGetValue(seatCode, out var reservation) &&
                        reservation.PassengerName != null && 
                        reservation.PassengerName.Equals(userFullName, StringComparison.OrdinalIgnoreCase))
                    {
                        ownerPassengerIndex = i;
                        break;
                    }
                }
            }
        }

        var passengers = Enumerable.Range(0, booking.PassengerCount)
            .Select(passengerIndex =>
            {
                var seatNumber = passengerIndex < seatCodes.Length ? seatCodes[passengerIndex] : null;
                seatReservationsByCode.TryGetValue(seatNumber ?? string.Empty, out var seatReservation);

                var extras = (booking.Extras ?? new List<BookingExtra>())
                    .Where(extra => extra.PassengerIndex == passengerIndex && extra.ExtraOption is not null)
                    .GroupBy(extra => new { Category = extra.ExtraOption!.Category.ToString(), extra.ExtraOptionId, extra.ExtraOption.Title })
                    .Select(group => new AdminBookingPassengerExtraResponse
                    {
                        Category = group.Key.Category,
                        Title = group.Key.Title,
                        Quantity = group.Sum(extra => extra.Quantity)
                    })
                    .ToList();

                // Try to find persisted passenger information from database
                var persistedPassenger = booking.Passengers?.FirstOrDefault(p => p.PassengerIndex == passengerIndex);

                // Create passenger response with persisted information if available
                var passengerResponse = new AdminBookingPassengerResponse
                {
                    PassengerIndex = passengerIndex,
                    // Use persisted passenger info if available, otherwise fall back to seat reservation name
                    FullName = persistedPassenger != null 
                        ? $"{persistedPassenger.FirstName} {persistedPassenger.LastName}".Trim()
                        : seatReservation?.PassengerName,
                    FirstName = persistedPassenger?.FirstName,
                    LastName = persistedPassenger?.LastName,
                    DateOfBirth = persistedPassenger?.DateOfBirth?.ToString("dd.MM.yyyy"),
                    Gender = persistedPassenger?.Gender,
                    Nationality = persistedPassenger?.Nationality,
                    DocumentType = persistedPassenger?.DocumentType,
                    DocumentSubtype = persistedPassenger?.DocumentSubtype,
                    FinCode = persistedPassenger?.FinCode,
                    SerialNumber = persistedPassenger?.SerialNumber,
                    DocumentNumber = persistedPassenger?.DocumentNumber,
                    DocumentExpiryDate = persistedPassenger?.DocumentExpiryDate?.ToString("dd.MM.yyyy"),
                    CountryCallingCode = persistedPassenger?.PhoneCountryCode,
                    PhonePrefix = persistedPassenger?.PhonePrefix,
                    PhoneNumber = persistedPassenger?.PhoneNumber,
                    SeatNumber = seatNumber,
                    SeatType = seatReservation?.SeatType.ToString(),
                    Extras = extras
                };

                // If no persisted passenger but this is the owner, try to populate with user profile information
                if (persistedPassenger == null && 
                    ownerPassengerIndex.HasValue && 
                    ownerPassengerIndex.Value == passengerIndex && 
                    !string.IsNullOrEmpty(booking.UserId))
                {
                    var user = booking.User;
                    if (user != null)
                    {
                        // Populate with user profile data for the owner passenger
                        passengerResponse.FirstName = user.FirstName;
                        passengerResponse.LastName = user.LastName;
                        passengerResponse.FullName = $"{user.FirstName} {user.LastName}";
                        passengerResponse.DateOfBirth = user.BirthDate != default ? user.BirthDate.ToString("dd.MM.yyyy") : null;
                        passengerResponse.Gender = user.Gender.ToString().ToLowerInvariant();
                        passengerResponse.Nationality = user.CitizenshipCountryCode;
                        passengerResponse.DocumentType = user.DocumentType.ToString().ToLowerInvariant();
                        passengerResponse.DocumentNumber = user.DocumentNumber;
                        passengerResponse.DocumentExpiryDate = user.ExpiryDate != default ? user.ExpiryDate.ToString("dd.MM.yyyy") : null;
                        
                        // Parse phone information if available
                        if (!string.IsNullOrEmpty(user.PhoneNumber) && !string.IsNullOrEmpty(user.PhoneCountryCode))
                        {
                            // For Azerbaijan, attempt to parse calling code and prefix
                            if (user.PhoneCountryCode.Equals("AZ", StringComparison.OrdinalIgnoreCase))
                            {
                                passengerResponse.CountryCallingCode = "+994";
                                if (user.PhoneNumber.StartsWith("+994"))
                                {
                                    var phoneWithoutCode = user.PhoneNumber.Substring(4);
                                    if (phoneWithoutCode.Length >= 9)
                                    {
                                        passengerResponse.PhonePrefix = phoneWithoutCode.Substring(0, 2);
                                        passengerResponse.PhoneNumber = phoneWithoutCode.Substring(2);
                                    }
                                    else
                                    {
                                        passengerResponse.PhoneNumber = phoneWithoutCode;
                                    }
                                }
                                else
                                {
                                    passengerResponse.PhoneNumber = user.PhoneNumber;
                                }
                            }
                        }
                    }
                }

                return passengerResponse;
            })
            .ToList();

        return new AdminBookingDetailResponse
        {
            // System Information
            Id = booking.Id,
            UserId = booking.UserId,
            FlightId = booking.FlightId,
            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt,

            // Booking Details
            CabinClass = booking.CabinClass.ToString(),
            TripType = booking.TripType.ToString(),
            DepartureDate = booking.DepartureDate.ToString("yyyy-MM-dd"),
            ReturnDate = booking.ReturnDate?.ToString("yyyy-MM-dd"),
            SelectedSeat = booking.SelectedSeat,
            SelectedSeatType = booking.SelectedSeatType?.ToString(),

            // Pricing
            TicketPrice = booking.TicketPrice,
            SeatExtraTotal = booking.SeatExtraTotal,
            ExtrasTotal = booking.ExtrasTotal,
            GrandTotal = booking.GrandTotal,
            Currency = latestPayment?.Currency.ToUpper() ?? "USD",

            // Payment Information
            PaymentStatus = latestPayment?.Status.ToString(),
            PaymentMethod = latestPayment != null ? "Stripe Card Payment" : null,
            RefundAmount = totalRefundAmount > 0 ? totalRefundAmount : null,
            PaymentIntentId = latestPayment?.PaymentIntentId,
            TransactionId = latestPayment?.TransactionId,
            PaymentCreatedAt = latestPayment?.CreatedAt,

            // Timeline
            CheckInTime = checkInTime,
            CancellationTime = cancellationTime,

            // Additional Info
            SelectedExtras = selectedExtras,
            SeatReservationCount = booking.SeatReservations?.Count ?? 0,
            OwnerPassengerIndex = ownerPassengerIndex,
            Passengers = passengers
        };
    }

    /// <summary>
    /// Cancels a booking as admin (applies same refund rules as customer cancellation).
    /// Uses the same cancellation logic without userId validation.
    /// </summary>
    public async Task CancelBookingAsync(
        string bookingReference,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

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

        // Flight status alone governs admin cancellation. Reservation and check-in
        // statuses must never override this historical-record protection.
        if (flightStatus == FlightStatus.Departed)
        {
            throw new InvalidOperationException("Cannot cancel reservation - flight has already departed.");
        }

        if (flightStatus == FlightStatus.Completed)
        {
            throw new InvalidOperationException("Cannot cancel reservation - flight has been completed.");
        }

        if (flightStatus != FlightStatus.Scheduled)
        {
            throw new InvalidOperationException($"Cannot cancel reservation - flight status is {booking.Flight?.Status}.");
        }

        // ADMIN CANCELLATION: Always 100% refund
        // Admin cancellation is an administrative action, not bound by user cancellation policies
        const int refundPercent = 100;

        // Cancel the booking with 100% refund
        await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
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
                CanCancel = settings.AllowCancellationAfterCheckin,
                RefundPercent = 0,
                RefundAmount = 0,
                ReasonKey = "cancel_reason_after_checkin",
                DepartureUtc = DateTime.MinValue,
                HoursUntilDeparture = double.NegativeInfinity
            };
        }

        // Already cancelled
        if (booking.Status == BookingStatus.Cancelled)
        {
            return new CancellationEligibilityResponse
            {
                CanCancel = false,
                RefundPercent = 0,
                RefundAmount = 0,
                ReasonKey = "cancel_reason_already_cancelled",
                DepartureUtc = DateTime.MinValue,
                HoursUntilDeparture = double.NegativeInfinity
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

        var now = DateTime.UtcNow;
        var hoursLeft = (departureUtc - now).TotalHours;
        var ticketPrice = booking.TicketPrice;

        bool canCancel;
        int refundPercent;
        string reasonKey;

        if (hoursLeft < 0)
        {
            // Flight already departed
            canCancel = false;
            refundPercent = 0;
            reasonKey = "cancel_reason_departed";
        }
        else if (hoursLeft < 3)
        {
            // Less than 3 hours: check policy
            canCancel = settings.AllowCancellationUnder3h;
            refundPercent = 0;
            reasonKey = "cancel_reason_under_3h";
        }
        else if (hoursLeft < 24)
        {
            // 3-24 hours: 50% refund
            canCancel = true;
            refundPercent = 50;
            reasonKey = "cancel_reason_3h_to_24h";
        }
        else if (hoursLeft < 168) // 7 days = 168 hours
        {
            // 24h-7d: 80% refund
            canCancel = true;
            refundPercent = 80;
            reasonKey = "cancel_reason_24h_to_7d";
        }
        else
        {
            // >7 days: 100% refund
            canCancel = true;
            refundPercent = 100;
            reasonKey = "cancel_reason_over_7d";
        }

        var refundAmount = ticketPrice * (refundPercent / 100.0m);

        return new CancellationEligibilityResponse
        {
            CanCancel = canCancel,
            RefundPercent = refundPercent,
            RefundAmount = refundAmount,
            ReasonKey = reasonKey,
            DepartureUtc = departureUtc,
            HoursUntilDeparture = hoursLeft
        };
    }

    /// <summary>
    /// Permanently deletes a booking as admin.
    /// Handles all booking statuses correctly:
    /// - Cancelled: directly deleted (no additional processing)
    /// - Pending/Confirmed: cancelled with refund using current policy, then deleted
    /// - CheckedIn: cancelled with refund using booking's policy snapshot, then deleted
    /// </summary>
    public async Task DeleteBookingAsync(
        string bookingReference,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        if (booking.Flight is null && booking.FlightId.HasValue)
            booking.Flight = await _flightRepository.GetByIdAsync(booking.FlightId.Value, cancellationToken);

        var flightStatus = booking.Flight is null
            ? FlightStatus.Completed
            : FlightStatusHelper.ComputeFlightStatus(booking.Flight);

        if (flightStatus is FlightStatus.Departed or FlightStatus.Completed)
            throw new InvalidOperationException(
                "Reservations for in-progress or completed flights are historical records and cannot be deleted.");

        // PROTECTION: If already cancelled, reject the request
        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new InvalidOperationException($"Booking {bookingReference} is already cancelled.");
        }

        // ADMIN CANCELLATION: Always 100% refund
        // Flight status already authorized this admin cancellation. Reservation and
        // check-in state do not override it.
        const int refundPercent = 100;
        await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task PermanentlyDeleteBookingAsync(
        string bookingReference,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByReferenceAsync(bookingReference, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingReference} not found.");

        if (booking.Flight is null && booking.FlightId.HasValue)
            booking.Flight = await _flightRepository.GetByIdAsync(booking.FlightId.Value, cancellationToken);

        var flightStatus = booking.Flight is null
            ? FlightStatus.Completed
            : FlightStatusHelper.ComputeFlightStatus(booking.Flight);

        if (flightStatus == FlightStatus.Departed)
            throw new InvalidOperationException(
                "Reservations for in-progress flights cannot be deleted.");

        // Completed-flight reservations may be deleted without cancellation. All
        // other reservations retain the existing cancelled-only delete rule.
        if (booking.Status != BookingStatus.Cancelled && flightStatus != FlightStatus.Completed)
        {
            throw new InvalidOperationException($"Only cancelled bookings or reservations for completed flights can be deleted. Booking {bookingReference} has status: {booking.Status}");
        }

        // Clean up related data (BookingExtras, SeatReservations are cascade-deleted by EF)
        // Release any held resources (should already be released during cancellation, but double-check)
        await ReleaseBookingResourcesAsync(booking, cancellationToken);

        // Physically delete the booking
        _bookingRepository.Remove(booking);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Calculates refund percentage based on current system settings.
    /// </summary>
    private int CalculateRefundPercent(Booking booking, SystemSettings settings)
    {
        // Compute departure UTC
        DateTime departureUtc;
        if (booking.Flight is not null)
        {
            departureUtc = FlightStatusHelper.GetOutboundDepartureUtc(booking.Flight);
        }
        else
        {
            departureUtc = booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var hoursLeft = (departureUtc - DateTime.UtcNow).TotalHours;

        if (hoursLeft < 0)
            return 0; // Flight already departed
        else if (hoursLeft < 3)
            return settings.AllowCancellationUnder3h ? 0 : 0;
        else if (hoursLeft < 24)
            return settings.Refund3hTo24h;
        else if (hoursLeft < 168) // 7 days
            return settings.Refund24hTo7d;
        else
            return settings.RefundOver7Days;
    }

    /// <summary>
    /// Calculates refund percentage from booking's policy snapshot.
    /// Falls back to 0 if no snapshot exists.
    /// </summary>
    private int CalculateRefundPercentFromSnapshot(Booking booking)
    {
        // If no policy snapshot exists, no refund
        if (!booking.PolicyRefundOver7Days.HasValue)
            return 0;

        // Compute departure UTC
        DateTime departureUtc;
        if (booking.Flight is not null)
        {
            departureUtc = booking.Flight.FlightDate
                .ToDateTime(booking.Flight.DepartureTime, DateTimeKind.Utc);
        }
        else
        {
            departureUtc = booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var hoursLeft = (departureUtc - DateTime.UtcNow).TotalHours;

        if (hoursLeft < 0)
            return 0; // Flight already departed
        else if (hoursLeft < 3)
            return (booking.PolicyAllowCancellationUnder3h ?? false) ? 0 : 0;
        else if (hoursLeft < 24)
            return booking.PolicyRefund3hTo24h ?? 0;
        else if (hoursLeft < 168) // 7 days
            return booking.PolicyRefund24hTo7d ?? 0;
        else
            return booking.PolicyRefundOver7Days ?? 0;
    }

    /// <summary>
    /// Cancels a booking and processes refund based on specified percentage.
    /// </summary>
    private async Task CancelBookingWithRefundAsync(
        Booking booking,
        int refundPercent,
        CancellationToken cancellationToken)
    {
        // Mark as cancelled
        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;

        // Release seats and resources
        await ReleaseBookingResourcesAsync(booking, cancellationToken);

        // Create refund transaction if refundPercent > 0
        if (refundPercent > 0)
        {
            var refundAmountDecimal = booking.GrandTotal * (refundPercent / 100.0m);
            var refundAmountCents = (long)(refundAmountDecimal * 100); // Convert to cents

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
        }

        // Explicitly update the booking entity
        _bookingRepository.Update(booking);
    }

    /// <summary>
    /// Releases all resources associated with a booking (seats, reservations).
    /// </summary>
    private async Task ReleaseBookingResourcesAsync(
        Booking booking,
        CancellationToken cancellationToken)
    {
        // Release seats using SeatReservations (which have CabinClass)
        if (booking.SeatReservations?.Any() == true)
        {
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
                    seat.Status = SeatStatus.Available;
                    _seatRepository.Update(seat);
                }

                // Remove the SeatReservation record
                _seatReservationRepository.Remove(seatReservation);
            }
        }
    }

    /// <summary>
    /// Cancels a flight and handles all associated reservations with proper refund logic.
    /// Used when admin manually cancels a flight, or when airport/aircraft is deleted.
    /// </summary>
    private async Task CancelFlightAndHandleReservationsAsync(
        int flightId,
        CancellationToken cancellationToken)
    {
        // Get the flight
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight == null) return;

        // Set flight to cancelled
        flight.Status = FlightStatus.Cancelled;
        _flightRepository.Update(flight);

        // Get all bookings for this flight
        var bookings = await _bookingRepository.GetByFlightIdAsync(flightId, cancellationToken);
        var bookingsList = bookings.ToList();

        // Load system settings for current policy
        var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);

        foreach (var booking in bookingsList)
        {
            // Skip if already cancelled
            if (booking.Status == BookingStatus.Cancelled)
                continue;

            // Assign flight reference for refund calculation
            booking.Flight = flight;

            // ADMIN FLIGHT CANCELLATION: Always 100% refund
            // When admin cancels a flight, all reservations get full refund regardless of timing
            const int refundPercent = 100;

            // Cancel the booking with 100% refund
            await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Gets all users for the admin panel users table.
    /// Excludes the admin account.
    /// </summary>
    public async Task<List<AdminUserListItemResponse>> GetAllUsersAsync(
        CancellationToken cancellationToken = default)
    {
        // Get all users except admin
        var users = await _userManager.Users
            .Where(u => u.ParticipantNumber != "EP-11111111" && u.Email != "eiphorus.airlines@gmail.com")
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = new List<AdminUserListItemResponse>();

        foreach (var user in users)
        {
            // Determine user status based on email confirmation
            // EmailConfirmed = true  → "Verified"
            // EmailConfirmed = false → "Registered" (not yet verified)
            string status = user.EmailConfirmed ? "Verified" : "Registered";

            result.Add(new AdminUserListItemResponse
            {
                Id = user.Id,
                FullName = $"{user.FirstName} {user.LastName}",
                ParticipantNumber = user.ParticipantNumber,
                Email = user.Email ?? "-",
                PhoneNumber = user.PhoneNumber ?? "-",
                Status = status,
                FirstName = string.IsNullOrWhiteSpace(user.FirstName) ? null : user.FirstName,
                LastName = string.IsNullOrWhiteSpace(user.LastName) ? null : user.LastName,
                BirthDate = user.BirthDate != default ? user.BirthDate.ToString("yyyy-MM-dd") : null,
                Gender = user.Gender.ToString(),
                CitizenshipCountryCode = string.IsNullOrWhiteSpace(user.CitizenshipCountryCode) ? null : user.CitizenshipCountryCode,
                DocumentType = user.DocumentType.ToString(),
                DocumentNumber = string.IsNullOrWhiteSpace(user.DocumentNumber) ? null : user.DocumentNumber,
                ExpiryDate = user.ExpiryDate != default ? user.ExpiryDate.ToString("yyyy-MM-dd") : null,
                PhoneCountryCode = string.IsNullOrWhiteSpace(user.PhoneCountryCode) ? null : user.PhoneCountryCode,
                CreatedAt = user.CreatedAt
            });
        }

        return result;
    }

    /// <summary>
    /// Deletes a user account with proper reservation handling (admin only).
    /// 
    /// Logic:
    /// 1. Checked-in reservations: Preserve intact with snapshotted rules (no cancellation)
    /// 2. Pending/Confirmed reservations: Apply current reservation rules for cancellation/refund
    /// 3. Already cancelled/completed: Preserve as-is
    /// 4. Anonymize user but preserve all booking history and relationships
    /// 5. Never orphan records - set UserId to null to maintain referential integrity
    /// 
    /// Prevents deletion of admin account.
    /// </summary>
    public async Task DeleteUserAccountAsync(string userId, CancellationToken cancellationToken = default)
    {
        // ── 1. Validate user exists and is not admin ──────────────────────
        var user = await _userManager.FindByIdAsync(userId);
        
        if (user == null)
        {
            throw new KeyNotFoundException($"User with ID {userId} not found.");
        }

        // Prevent deletion of admin account
        if (user.ParticipantNumber == "EP-11111111" || user.Email == "eiphorus.airlines@gmail.com")
        {
            throw new InvalidOperationException("Cannot delete the admin account.");
        }

        // ── 2. Get all user's bookings ────────────────────────────────────
        var allBookings = await _bookingRepository.GetAllAsync(cancellationToken);
        var userBookings = allBookings.Where(b => b.UserId == userId).ToList();

        // ── 3. Load current system reservation rules ──────────────────────
        var systemSettings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);
        if (systemSettings == null)
        {
            // Fallback: if system settings don't exist, use safe defaults
            systemSettings = new SystemSettings
            {
                RefundOver7Days = 100,
                Refund24hTo7d = 80,
                Refund3hTo24h = 50,
                AllowCancellationUnder3h = false,
                AllowCancellationAfterCheckin = false
            };
        }

        // ── 4. Process each booking based on its status ───────────────────
        foreach (var booking in userBookings)
        {
            // Skip if flight was deleted
            if (!booking.FlightId.HasValue) continue;
            
            // Load related flight data
            var flight = await _flightRepository.GetByIdAsync(booking.FlightId.Value, cancellationToken);
            if (flight == null) continue; // Skip if flight not found

            if (booking.Status == BookingStatus.CheckedIn)
            {
                // ══════════════════════════════════════════════════════════
                // CHECKED-IN RESERVATIONS: Preserve intact
                // ══════════════════════════════════════════════════════════
                // - Do NOT cancel
                // - Do NOT release seats
                // - Keep all price snapshots
                // - Keep snapshotted reservation rules (already saved at check-in)
                // - Passenger continues their journey normally
                
                // Nullify UserId to anonymize (but preserve booking history)
                booking.UserId = null;
                booking.UpdatedAt = DateTime.UtcNow;
                _bookingRepository.Update(booking);
            }
            else if (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed)
            {
                // ══════════════════════════════════════════════════════════
                // PENDING/CONFIRMED RESERVATIONS: Apply current rules
                // ══════════════════════════════════════════════════════════
                
                // Calculate time until departure
                // Combine FlightDate (DateOnly) + DepartureTime (TimeOnly) as UTC
                var departureUtc = flight.FlightDate.ToDateTime(flight.DepartureTime, DateTimeKind.Utc);
                var hoursUntilDeparture = (departureUtc - DateTime.UtcNow).TotalHours;

                // Determine if cancellation is allowed and refund percentage
                bool canCancel = true;
                int refundPercent = 0;

                if (hoursUntilDeparture < 0)
                {
                    // Flight already departed - keep booking as-is (will be cleaned up by cleanup service)
                    canCancel = false;
                }
                else if (hoursUntilDeparture < 3)
                {
                    // Less than 3 hours before departure
                    canCancel = systemSettings.AllowCancellationUnder3h;
                    refundPercent = 0; // No refund within 3 hours
                }
                else if (hoursUntilDeparture < 24)
                {
                    // 3-24 hours before departure
                    refundPercent = systemSettings.Refund3hTo24h;
                }
                else if (hoursUntilDeparture < 168) // 7 days = 168 hours
                {
                    // 24 hours to 7 days before departure
                    refundPercent = systemSettings.Refund24hTo7d;
                }
                else
                {
                    // More than 7 days before departure
                    refundPercent = systemSettings.RefundOver7Days;
                }

                if (canCancel)
                {
                    // Cancel the booking with calculated refund percentage
                    // This reuses existing cancellation logic: marks as cancelled,
                    // releases seats, and processes refund
                    await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
                }
                
                // Nullify UserId to anonymize (preserve cancelled booking history)
                booking.UserId = null;
                booking.UpdatedAt = DateTime.UtcNow;
                _bookingRepository.Update(booking);
            }
            else if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Completed)
            {
                // ══════════════════════════════════════════════════════════
                // CANCELLED/COMPLETED: Already processed, just anonymize
                // ══════════════════════════════════════════════════════════
                
                booking.UserId = null;
                booking.UpdatedAt = DateTime.UtcNow;
                _bookingRepository.Update(booking);
            }
        }

        // ── 5. Save all booking changes in transaction ────────────────────
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // ── 6. Delete the user account ────────────────────────────────────
        // At this point:
        // - All checked-in bookings are preserved with UserId=null
        // - All pending/confirmed bookings are cancelled per current rules and anonymized
        // - All cancelled/completed bookings are anonymized
        // - All booking history, payments, refunds, seat/extras snapshots preserved
        // - No orphaned records
        
        var result = await _userManager.DeleteAsync(user);
        
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to delete user: {errors}");
        }
    }

    /// <summary>
    /// Gets all flights for the admin panel flights table.
    /// </summary>
    public async Task<List<AdminFlightListItemResponse>> GetAllFlightsAsync(
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        // Get all flights with related entities
        var flights = await _flightRepository.GetAllAsync(cancellationToken);

        var result = new List<AdminFlightListItemResponse>();

        foreach (var flight in flights)
        {
            // Calculate reserved seats
            int reservedSeats = flight.TotalSeats - flight.AvailableSeats;

            // Get booking statistics
            var flightBookings = await _bookingRepository.GetByFlightIdAsync(flight.Id, cancellationToken);
            var bookingsList = flightBookings.ToList();
            int totalBookings = bookingsList.Count;
            int confirmedBookings = bookingsList.Count(b => b.Status == BookingStatus.Confirmed);
            int checkedInBookings = bookingsList.Count(b => b.Status == BookingStatus.CheckedIn);
            int cancelledBookings = bookingsList.Count(b => b.Status == BookingStatus.Cancelled);

            // Get checked-in passengers count
            var seatReservations = await _seatReservationRepository.GetAllAsync(cancellationToken);
            int checkedInPassengers = seatReservations
                .Count(sr => sr.FlightId == flight.Id && sr.IsCheckedIn);

            // Format departure date and time
            string departureDate = flight.FlightDate.ToString("yyyy-MM-dd");
            string departureTime = flight.DepartureTime.ToString("HH:mm");

            // Use stored departure and arrival times from the database (local times)
            var departureDateTime = flight.FlightDate.ToDateTime(flight.DepartureTime);

            // Use the stored ArrivalTime directly — it is already the correct local time at the destination.
            // Calculate arrival date using timezone-aware conversion (same logic as MappingProfile)
            string arrivalTime = flight.ArrivalTime.ToString("HH:mm");
            var arrivalDateOnly = flight.CalculateArrivalDate();
            string arrivalDate = arrivalDateOnly.ToString("yyyy-MM-dd");

            // Compute UTC offset from TimeZoneId
            string departureUtcOffset = ComputeUtcOffset(flight.DepartureAirport?.TimeZoneId, departureDateTime);
            string arrivalUtcOffset = ComputeUtcOffset(flight.ArrivalAirport?.TimeZoneId, departureDateTime);

            // Use localized city names based on language parameter
            string departureCity = language.ToLower() switch
            {
                "az" => flight.DepartureAirport?.CityAz ?? "-",
                "ru" => flight.DepartureAirport?.CityRu ?? "-",
                _ => flight.DepartureAirport?.CityEn ?? "-"
            };
            
            string arrivalCity = language.ToLower() switch
            {
                "az" => flight.ArrivalAirport?.CityAz ?? "-",
                "ru" => flight.ArrivalAirport?.CityRu ?? "-",
                _ => flight.ArrivalAirport?.CityEn ?? "-"
            };

            result.Add(new AdminFlightListItemResponse
            {
                Id = flight.Id,
                FlightNumber = flight.FlightNumber,
                RouteFrom = flight.RouteFrom,
                RouteTo = flight.RouteTo,
                TripType = flight.TripType.ToString(),
                AircraftModel = flight.Aircraft?.Model ?? "-",
                DepartureDate = departureDate,
                DepartureTime = departureTime,
                DepartureCity = departureCity,
                DepartureUtcOffset = departureUtcOffset,
                ArrivalDate = arrivalDate,
                ArrivalTime = arrivalTime,
                ArrivalCity = arrivalCity,
                ArrivalUtcOffset = arrivalUtcOffset,
                Status = flight.Status.ToString(),
                PriceEconomy = flight.PriceEconomy,
                PricePremiumEconomy = flight.PricePremiumEconomy,
                PriceBusiness = flight.PriceBusiness,
                PriceFirst = flight.PriceFirst,
                DurationMinutes = flight.DurationMinutes,
                TotalSeats = flight.TotalSeats,
                AvailableSeats = flight.AvailableSeats,
                ReservedSeats = reservedSeats,
                CheckedInPassengers = checkedInPassengers,
                TotalBookings = totalBookings,
                ConfirmedBookings = confirmedBookings,
                CheckedInBookings = checkedInBookings,
                CancelledBookings = cancelledBookings
            });
        }

        return result;
    }

    /// <summary>
    /// Computes UTC offset string from IANA TimeZoneId.
    /// </summary>
    private string ComputeUtcOffset(string? timeZoneId, DateTime dateTime)
    {
        if (string.IsNullOrEmpty(timeZoneId))
            return "UTC+0";

        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            var offset = timeZone.GetUtcOffset(dateTime);
            var hours = offset.Hours;
            var sign = hours >= 0 ? "+" : "";
            return $"UTC{sign}{hours}";
        }
        catch
        {
            // IANA lookup failed (Windows) — try mapping to Windows timezone ID
            if (_ianaToWindowsMap.TryGetValue(timeZoneId, out var windowsId))
            {
                try
                {
                    var timeZone = TimeZoneInfo.FindSystemTimeZoneById(windowsId);
                    var offset = timeZone.GetUtcOffset(dateTime);
                    var hours = offset.Hours;
                    var sign = hours >= 0 ? "+" : "";
                    return $"UTC{sign}{hours}";
                }
                catch { /* fall through */ }
            }

            // Last-resort: return the known static offset from the IANA map
            if (_ianaStaticOffsets.TryGetValue(timeZoneId, out var staticOffset))
                return staticOffset;

            return "UTC+0";
        }
    }

    // IANA id → Windows timezone id for cross-platform fallback
    private static readonly Dictionary<string, string> _ianaToWindowsMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Asia/Abu_Dhabi",   "Arabian Standard Time" },
        { "Asia/Dubai",       "Arabian Standard Time" },
        { "Asia/Baku",        "Azerbaijan Standard Time" },
        { "Asia/Istanbul",    "Turkey Standard Time" },
        { "Europe/London",    "GMT Standard Time" },
        { "Europe/Paris",     "Romance Standard Time" },
        { "America/New_York", "Eastern Standard Time" },
        { "Asia/Tokyo",       "Tokyo Standard Time" },
        { "Europe/Moscow",    "Russian Standard Time" },
    };

    // Static UTC offset fallback (for environments where neither IANA nor Windows tzdb is available)
    private static readonly Dictionary<string, string> _ianaStaticOffsets = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Asia/Abu_Dhabi",   "UTC+4" },
        { "Asia/Dubai",       "UTC+4" },
        { "Asia/Baku",        "UTC+4" },
        { "Asia/Istanbul",    "UTC+3" },
        { "Europe/London",    "UTC+0" },
        { "Europe/Paris",     "UTC+1" },
        { "America/New_York", "UTC-5" },
        { "Asia/Tokyo",       "UTC+9" },
        { "Europe/Moscow",    "UTC+3" },
    };

    /// <summary>
    /// Permanently deletes a flight as admin.
    /// Handles all associated reservations first according to their status.
    /// </summary>
    public async Task DeleteFlightAsync(int flightId, CancellationToken cancellationToken = default)
    {
        // Get the flight
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken)
            ?? throw new KeyNotFoundException($"Flight with ID {flightId} not found.");

        // Only allow deletion of scheduled flights
        if (flight.Status != FlightStatus.Scheduled)
        {
            throw new InvalidOperationException(
                $"Only scheduled flights can be deleted. Flight {flight.FlightNumber} has status: {flight.Status}");
        }

        // Get all bookings for this flight
        var bookings = await _bookingRepository.GetByFlightIdAsync(flightId, cancellationToken);
        var bookingsList = bookings.ToList();

        // ═══════════════════════════════════════════════════════════════
        // Step 1: Cancel all bookings with appropriate refund
        // ═══════════════════════════════════════════════════════════════
        foreach (var booking in bookingsList)
        {
            // Load the Flight relationship for refund calculation
            booking.Flight = flight;
            
            if (booking.Status == BookingStatus.Cancelled)
            {
                // Already cancelled - keep it as is
                continue;
            }
            else if (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed)
            {
                // Pending/Confirmed - cancel with current policy
                var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);
                var refundPercent = CalculateRefundPercent(booking, settings);
                await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
            }
            else if (booking.Status == BookingStatus.CheckedIn)
            {
                // CheckedIn - cancel with booking's policy snapshot
                var refundPercent = CalculateRefundPercentFromSnapshot(booking);
                await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
            }
        }

        // Save booking cancellations
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // ═══════════════════════════════════════════════════════════════
        // Step 2: Release resources for all bookings
        // ═══════════════════════════════════════════════════════════════
        foreach (var booking in bookingsList)
        {
            await ReleaseBookingResourcesAsync(booking, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // ═══════════════════════════════════════════════════════════════
        // Step 3: Delete all dependent entities that have FK constraints to Flight
        // ═══════════════════════════════════════════════════════════════

        // 1. Delete all CabinPassengerReservations for this flight
        var cabinReservations = await _cabinPassengerReservationRepository
            .FindAsync(cpr => cpr.FlightId == flightId, cancellationToken);
        
        foreach (var cabinReservation in cabinReservations)
        {
            _cabinPassengerReservationRepository.Remove(cabinReservation);
        }

        // 2. Delete all SeatReservations for this flight
        var seatReservations = await _seatReservationRepository
            .FindAsync(sr => sr.FlightId == flightId, cancellationToken);
        
        foreach (var seatReservation in seatReservations)
        {
            _seatReservationRepository.Remove(seatReservation);
        }

        // 3. Delete all Seats for this flight
        var seats = await _seatRepository.GetSeatsByFlightAsync(flightId, cancellationToken);
        
        foreach (var seat in seats)
        {
            _seatRepository.Remove(seat);
        }

        // Save all dependent entity deletions
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // ═══════════════════════════════════════════════════════════════
        // Step 4: Set FlightId to null for all cancelled bookings
        // This removes the FK constraint preventing flight deletion
        // ═══════════════════════════════════════════════════════════════
        foreach (var booking in bookingsList)
        {
            booking.FlightId = null;
            booking.Flight = null;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // ═══════════════════════════════════════════════════════════════
        // Step 5: Now delete the flight itself
        // ═══════════════════════════════════════════════════════════════
        _flightRepository.Remove(flight);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Gets all aircrafts for the admin panel aircrafts table.
    /// </summary>
    public async Task<List<AdminAircraftListItemResponse>> GetAllAircraftsAsync(
        CancellationToken cancellationToken = default)
    {
        // Get all aircrafts
        var aircrafts = await _aircraftRepository.GetAllAsync(cancellationToken);
        
        // Get all cabins
        var allCabins = await _aircraftCabinRepository.GetAllAsync(cancellationToken);
        
        // Get all flights
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);

        var result = new List<AdminAircraftListItemResponse>();

        foreach (var aircraft in aircrafts)
        {
            // Get cabins for this aircraft
            var cabins = allCabins.Where(c => c.AircraftId == aircraft.Id).ToList();

            // Calculate seat counts per cabin class
            int economySeats = 0;
            int businessSeats = 0;
            int premiumEconomySeats = 0;
            int firstClassSeats = 0;
            int totalCapacity = 0;

            var cabinInfoList = new List<CabinInfo>();

            foreach (var cabin in cabins)
            {
                // Calculate seat count for this cabin
                // Parse seat letters from JSON
                var seatLetters = System.Text.Json.JsonSerializer.Deserialize<List<string>>(cabin.SeatLettersJson) ?? new List<string>();
                int seatCount = cabin.Rows * seatLetters.Count;

                totalCapacity += seatCount;

                // Add to appropriate cabin class total
                switch (cabin.CabinClass)
                {
                    case CabinClass.Economy:
                        economySeats += seatCount;
                        break;
                    case CabinClass.Business:
                        businessSeats += seatCount;
                        break;
                    case CabinClass.PremiumEconomy:
                        premiumEconomySeats += seatCount;
                        break;
                    case CabinClass.First:
                        firstClassSeats += seatCount;
                        break;
                }

                // Add cabin info for modal
                cabinInfoList.Add(new CabinInfo
                {
                    CabinClass = cabin.CabinClass.ToString(),
                    Layout = cabin.Layout,
                    Rows = cabin.Rows,
                    SeatCount = seatCount
                });
            }

            // Count flights using this aircraft
            int totalFlights = allFlights.Count(f => f.AircraftId == aircraft.Id);
            int plannedFlightCount = allFlights.Count(f => f.AircraftId == aircraft.Id && f.Status == Domain.Enums.FlightStatus.Scheduled);
            int inProgressFlightCount = allFlights.Count(f => f.AircraftId == aircraft.Id && f.Status == Domain.Enums.FlightStatus.Departed);

            // Extract manufacturer from model name
            string manufacturer = ExtractManufacturer(aircraft.Model);

            result.Add(new AdminAircraftListItemResponse
            {
                Id = aircraft.Id,
                Model = aircraft.Model,
                Manufacturer = manufacturer,
                TotalCapacity = totalCapacity,
                TotalFlights = totalFlights,
                PlannedFlightCount = plannedFlightCount,
                InProgressFlightCount = inProgressFlightCount,
                EconomySeats = economySeats,
                BusinessSeats = businessSeats,
                PremiumEconomySeats = premiumEconomySeats,
                FirstClassSeats = firstClassSeats,
                Cabins = cabinInfoList
            });
        }

        return result;
    }

    /// <summary>
    /// Extracts manufacturer name from aircraft model.
    /// </summary>
    private string ExtractManufacturer(string model)
    {
        if (model.StartsWith("Airbus", StringComparison.OrdinalIgnoreCase))
            return "Airbus";
        if (model.StartsWith("Boeing", StringComparison.OrdinalIgnoreCase))
            return "Boeing";
        if (model.StartsWith("Embraer", StringComparison.OrdinalIgnoreCase))
            return "Embraer";
        if (model.StartsWith("Bombardier", StringComparison.OrdinalIgnoreCase))
            return "Bombardier";
        
        // Default: return first word
        var parts = model.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : "-";
    }

    /// <summary>
    /// Gets all airports for the admin panel airports table.
    /// </summary>
    public async Task<List<AdminAirportListItemResponse>> GetAllAirportsAsync(
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        // Get all airports
        var airports = await _airportRepository.GetAllAsync(cancellationToken);
        
        // Get all flights with navigation properties to enable status calculation
        var allFlights = (await _flightRepository.GetAllAsync(cancellationToken)).ToList();
        
        // Update flight statuses based on current time before calculating counts
        await UpdateFlightStatusesAsync(allFlights, cancellationToken);

        var result = new List<AdminAirportListItemResponse>();

        foreach (var airport in airports)
        {
            // Find all flights associated with this airport
            var associatedFlights = allFlights
                .Where(f => 
                    f.DepartureAirportId == airport.Id ||
                    f.ArrivalAirportId == airport.Id ||
                    f.ReturnDepartureAirportId == airport.Id ||
                    f.ReturnArrivalAirportId == airport.Id)
                .Distinct()
                .ToList();

            // Count flights by status
            int flightCount = associatedFlights.Count(f => f.Status != FlightStatus.Cancelled);
            int plannedFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Scheduled);
            int inProgressFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Departed);

            // Airport is active if it has planned or in-progress flights
            bool isActive = plannedFlightCount > 0 || inProgressFlightCount > 0;

            // Get localized name, city, country based on language
            string name = language.ToLower() switch
            {
                "az" => airport.NameAz,
                "ru" => airport.NameRu,
                _ => airport.NameEn
            };

            string city = language.ToLower() switch
            {
                "az" => airport.CityAz,
                "ru" => airport.CityRu,
                _ => airport.CityEn
            };

            string country = language.ToLower() switch
            {
                "az" => airport.CountryAz,
                "ru" => airport.CountryRu,
                _ => airport.CountryEn
            };

            result.Add(new AdminAirportListItemResponse
            {
                Id = airport.Id,
                Code = airport.Code,
                Name = name,
                City = city,
                Country = country,
                TimeZoneId = airport.TimeZoneId,
                FlightCount = flightCount,
                PlannedFlightCount = plannedFlightCount,
                InProgressFlightCount = inProgressFlightCount,
                IsActive = isActive
            });
        }

        return result;
    }

    /// <summary>
    /// Updates flight statuses based on current UTC time.
    /// Identical to FlightService logic - ensures status reflects current time before counting.
    /// </summary>
    private async Task UpdateFlightStatusesAsync(
        List<Flight> flights,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        bool hasChanges = false;

        foreach (var flight in flights)
        {
            var newStatus = FlightStatusHelper.ComputeFlightStatus(flight, now);

            if (newStatus != flight.Status)
            {
                flight.Status = newStatus;
                _flightRepository.Update(flight);
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Gets a single airport with all language fields for editing.
    /// </summary>
    public async Task<AdminAirportDetailResponse?> GetAirportByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var airport = await _airportRepository.GetByIdAsync(id, cancellationToken);
        if (airport == null)
            return null;

        // Get all flights to count usage
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
        int flightCount = allFlights.Count(f => 
            f.DepartureAirportId == airport.Id || 
            f.ArrivalAirportId == airport.Id);

        return new AdminAirportDetailResponse
        {
            Id = airport.Id,
            Code = airport.Code,
            NameAz = airport.NameAz,
            NameEn = airport.NameEn,
            NameRu = airport.NameRu,
            CityAz = airport.CityAz,
            CityEn = airport.CityEn,
            CityRu = airport.CityRu,
            CountryAz = airport.CountryAz,
            CountryEn = airport.CountryEn,
            CountryRu = airport.CountryRu,
            TimeZoneId = airport.TimeZoneId,
            FlightCount = flightCount,
            IsActive = flightCount > 0
        };
    }

    /// <summary>
    /// Creates a new airport.
    /// Validates that IATA code is unique.
    /// </summary>
    public async Task<int> CreateAirportAsync(
        CreateAirportRequest request,
        CancellationToken cancellationToken = default)
    {
        // Check if IATA code already exists
        var existingAirports = await _airportRepository.GetAllAsync(cancellationToken);
        if (existingAirports.Any(a => a.Code.Equals(request.Code, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Airport with IATA code '{request.Code}' already exists.");
        }

        // Create new airport entity
        var airport = new Airport
        {
            Code = request.Code.ToUpper(),
            NameAz = request.NameAz,
            NameEn = request.NameEn,
            NameRu = request.NameRu,
            CityAz = request.CityAz,
            CityEn = request.CityEn,
            CityRu = request.CityRu,
            CountryAz = request.CountryAz,
            CountryEn = request.CountryEn,
            CountryRu = request.CountryRu,
            TimeZoneId = request.TimeZoneId
        };

        await _airportRepository.AddAsync(airport, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return airport.Id;
    }

    /// <summary>
    /// Updates an existing airport.
    /// Validates that IATA code is unique (excluding current airport).
    /// </summary>
    public async Task UpdateAirportAsync(
        int id,
        UpdateAirportRequest request,
        CancellationToken cancellationToken = default)
    {
        // Find the airport
        var airport = await _airportRepository.GetByIdAsync(id, cancellationToken);
        if (airport == null)
        {
            throw new KeyNotFoundException($"Airport with ID {id} not found.");
        }

        // Check if airport has planned or in-progress flights
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
        
        var plannedFlightCount = allFlights.Count(f => 
            f.Status == FlightStatus.Scheduled &&
            (f.DepartureAirportId == id || 
             f.ArrivalAirportId == id ||
             f.ReturnDepartureAirportId == id ||
             f.ReturnArrivalAirportId == id));
        
        var inProgressFlightCount = allFlights.Count(f => 
            f.Status == FlightStatus.Departed &&
            (f.DepartureAirportId == id || 
             f.ArrivalAirportId == id ||
             f.ReturnDepartureAirportId == id ||
             f.ReturnArrivalAirportId == id));
        
        if (plannedFlightCount > 0 || inProgressFlightCount > 0)
        {
            throw new InvalidOperationException(
                $"Cannot edit this airport. It has {plannedFlightCount} planned and {inProgressFlightCount} in-progress flight(s). " +
                "Airport can only be edited when all flights are completed or cancelled.");
        }

        // Check if IATA code is being changed and if new code already exists
        if (!airport.Code.Equals(request.Code, StringComparison.OrdinalIgnoreCase))
        {
            var existingAirports = await _airportRepository.GetAllAsync(cancellationToken);
            if (existingAirports.Any(a => a.Id != id && a.Code.Equals(request.Code, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Airport with IATA code '{request.Code}' already exists.");
            }
        }

        // Update airport fields
        airport.Code = request.Code.ToUpper();
        airport.NameAz = request.NameAz;
        airport.NameEn = request.NameEn;
        airport.NameRu = request.NameRu;
        airport.CityAz = request.CityAz;
        airport.CityEn = request.CityEn;
        airport.CityRu = request.CityRu;
        airport.CountryAz = request.CountryAz;
        airport.CountryEn = request.CountryEn;
        airport.CountryRu = request.CountryRu;
        airport.TimeZoneId = request.TimeZoneId;

        _airportRepository.Update(airport);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Deletes an airport.
    /// Only allowed if airport has no planned or in-progress flights.
    /// </summary>
    public async Task DeleteAirportAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        // Find the airport
        var airport = await _airportRepository.GetByIdAsync(id, cancellationToken);
        if (airport == null)
        {
            throw new KeyNotFoundException($"Airport with ID {id} not found.");
        }

        // Check if airport has planned or in-progress flights
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
        
        var plannedFlightCount = allFlights.Count(f => 
            f.Status == FlightStatus.Scheduled &&
            (f.DepartureAirportId == id || 
             f.ArrivalAirportId == id ||
             f.ReturnDepartureAirportId == id ||
             f.ReturnArrivalAirportId == id));
        
        var inProgressFlightCount = allFlights.Count(f => 
            f.Status == FlightStatus.Departed &&
            (f.DepartureAirportId == id || 
             f.ArrivalAirportId == id ||
             f.ReturnDepartureAirportId == id ||
             f.ReturnArrivalAirportId == id));
        
        if (plannedFlightCount > 0 || inProgressFlightCount > 0)
        {
            throw new InvalidOperationException(
                $"Cannot delete this airport. It has {plannedFlightCount} planned and {inProgressFlightCount} in-progress flight(s). " +
                "Airport can only be deleted when all flights are completed or cancelled.");
        }

        // Delete the airport
        _airportRepository.Remove(airport);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Generates comprehensive admin reports with optional date filtering.
    /// </summary>
    public async Task<AdminReportsResponse> GenerateReportsAsync(ReportFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var dateFrom = filter?.DateFrom ?? DateTime.UtcNow.AddYears(-1);
        var dateTo = filter?.DateTo ?? DateTime.UtcNow;

        // Get all bookings with details
        var allBookingsWithDetails = await _bookingRepository.GetAllWithDetailsAsync(cancellationToken);
        var bookings = allBookingsWithDetails
            .Where(b => b.CreatedAt >= dateFrom && b.CreatedAt <= dateTo)
            .ToList();

        // Get all flights (don't filter by date yet - we need all flights for active counts)
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
        
        // For flight report, filter by FlightDate
        var dateFromOnly = DateOnly.FromDateTime(dateFrom);
        var dateToOnly = DateOnly.FromDateTime(dateTo);
        var flightsInRange = allFlights
            .Where(f => 
                // Check outbound flight date
                (f.FlightDate >= dateFromOnly && f.FlightDate <= dateToOnly) ||
                // Also check return flight date for round-trip flights
                (f.ReturnFlightDate.HasValue && f.ReturnFlightDate.Value >= dateFromOnly && f.ReturnFlightDate.Value <= dateToOnly))
            .ToList();

        // Get all payment transactions for filtered bookings
        var allTransactions = await _paymentTransactionRepository.GetAllAsync(cancellationToken);
        var bookingIds = bookings.Select(b => b.Id).ToHashSet();
        var transactions = allTransactions
            .Where(pt => bookingIds.Contains(pt.BookingId))
            .ToList();

        // Booking Report
        // Use GetReservationStatus helper to match Admin Reservation List display logic
        var bookingReport = new BookingReportDto
        {
            TotalBookings = bookings.Count,
            ConfirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed),
            CheckedInBookings = bookings.Count(b => BookingCheckInHelper.IsCompleted(b)),
            CancelledBookings = bookings.Count(b => b.Status == BookingStatus.Cancelled),
            // "Gözləyir" (Pending) = not checked-in AND not cancelled
            // This matches the frontend logic: CheckInStatus != "Completed" AND Status != "Cancelled"
            PendingBookings = bookings.Count(b => 
                !BookingCheckInHelper.IsCompleted(b) && 
                b.Status != BookingStatus.Cancelled)
        };

        // Revenue Report - use PaymentTransactionStatus and AmountCents
        // TotalIncome: ALL successful payments (never decreases due to refunds)
        // TotalRefunds: ALL successful refunds
        // CurrentBalance: TotalIncome - TotalRefunds
        
        // ALL successful payments (including from cancelled bookings)
        var allSuccessfulPayments = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Payment)
            .Sum(pt => (long?)pt.AmountCents) ?? 0;

        // ALL successful refunds
        var refunds = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Refund)
            .Sum(pt => (long?)pt.AmountCents) ?? 0;

        // Current Balance = Total Income - Total Refunds
        var currentBalance = allSuccessfulPayments - refunds;

        var revenueReport = new RevenueReportDto
        {
            TotalIncome = allSuccessfulPayments / 100.0m,  // Total payments (never decreases)
            TotalRefunds = refunds / 100.0m,               // Total refunds
            CurrentBalance = currentBalance / 100.0m       // Net retained (Income - Refunds)
        };

        // Flight Report - filter by date range using flightsInRange
        var flightReport = new FlightReportDto
        {
            TotalFlights = flightsInRange.Count(),
            ScheduledFlights = flightsInRange.Count(f => f.Status == FlightStatus.Scheduled),
            InProgressFlights = flightsInRange.Count(f => f.Status == FlightStatus.Departed),
            CompletedFlights = flightsInRange.Count(f => f.Status == FlightStatus.Completed),
            CancelledFlights = flightsInRange.Count(f => f.Status == FlightStatus.Cancelled),
            DelayedFlights = flightsInRange.Count(f => f.Status == FlightStatus.Delayed)
        };

        // Passenger Report - count passengers from non-cancelled flights only
        // Get all flights with their current status
        var flightIdsForPassengers = allFlights
            .Where(f => f.Status == FlightStatus.Scheduled || 
                       f.Status == FlightStatus.Departed || 
                       f.Status == FlightStatus.Completed)
            .Select(f => f.Id)
            .ToHashSet();

        // Passenger Report - count passengers from non-cancelled bookings only
        var totalPassengers = bookings
            .Where(b => b.Status != BookingStatus.Cancelled && 
                       b.FlightId.HasValue &&
                       flightIdsForPassengers.Contains(b.FlightId.Value))
            .Sum(b => b.PassengerCount);

        var passengerReport = new PassengerReportDto
        {
            TotalPassengers = totalPassengers
        };

        // Airport Report - use ALL flights (not date-filtered) to determine active airports
        var allAirports = await _airportRepository.GetAllAsync(cancellationToken);
        
        // Count active airports: airports with Scheduled or Departed flights
        var activeAirportsCount = 0;
        foreach (var airport in allAirports)
        {
            var hasActiveFlights = allFlights.Any(f => 
                (f.DepartureAirportId == airport.Id || f.ArrivalAirportId == airport.Id) &&
                (f.Status == FlightStatus.Scheduled || f.Status == FlightStatus.Departed));
            
            if (hasActiveFlights)
                activeAirportsCount++;
        }
        
        var airportReport = new AirportReportDto
        {
            TotalAirports = allAirports.Count(),
            ActiveAirports = activeAirportsCount,
            InactiveAirports = allAirports.Count() - activeAirportsCount
        };

        // Aircraft Report - use ALL flights (not date-filtered) to determine active aircraft
        var allAircraft = await _aircraftRepository.GetAllAsync(cancellationToken);
        
        // Count active aircraft: aircraft with Scheduled or Departed flights
        var activeAircraftCount = allAircraft.Count(a => 
            allFlights.Any(f => f.AircraftId == a.Id && 
                               (f.Status == FlightStatus.Scheduled || f.Status == FlightStatus.Departed)));
        
        var aircraftReport = new AircraftReportDto
        {
            TotalAircraft = allAircraft.Count(),
            ActiveAircraft = activeAircraftCount,
            InactiveAircraft = allAircraft.Count() - activeAircraftCount
        };

        // Revenue by Month - calculate net revenue (payments - refunds) per month
        var paymentsByMonth = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Payment &&
                        pt.CreatedAt >= dateFrom && pt.CreatedAt <= dateTo)
            .GroupBy(pt => new { pt.CreatedAt.Year, pt.CreatedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Payments = g.Sum(pt => (long?)pt.AmountCents ?? 0),
                BookingIds = g.Select(pt => pt.BookingId).Distinct().ToList()
            })
            .ToList();

        var refundsByMonth = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Refund &&
                        pt.CreatedAt >= dateFrom && pt.CreatedAt <= dateTo)
            .GroupBy(pt => new { pt.CreatedAt.Year, pt.CreatedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Refunds = g.Sum(pt => (long?)pt.AmountCents ?? 0)
            })
            .ToList();

        var revenueByMonth = paymentsByMonth
            .Select(p =>
            {
                var monthRefunds = refundsByMonth
                    .FirstOrDefault(r => r.Year == p.Year && r.Month == p.Month)?.Refunds ?? 0;
                
                return new MonthlyRevenueDto
                {
                    Year = p.Year,
                    Month = p.Month,
                    MonthName = new DateTime(p.Year, p.Month, 1).ToString("MMMM yyyy"),
                    Revenue = (p.Payments - monthRefunds) / 100.0m, // Net revenue (payments - refunds)
                    BookingCount = p.BookingIds.Count
                };
            })
            .OrderBy(m => m.Year)
            .ThenBy(m => m.Month)
            .ToList();

        // Bookings by Status
        // Priority: CheckInStatus = Completed → CheckedIn
        //           Status = Cancelled → Cancelled
        //           Otherwise → Pending
        var totalBookingsCount = bookings.Count > 0 ? bookings.Count : 1;
        var bookingsByStatus = bookings
            .GroupBy(b => {
                var checkInStatus = BookingCheckInHelper.GetDisplayStatus(b);
                if (checkInStatus == "Completed")
                    return "CheckedIn";
                else if (b.Status == BookingStatus.Cancelled)
                    return "Cancelled";
                else
                    return "Pending";
            })
            .Select(g => new BookingStatusCountDto
            {
                Status = g.Key,
                Count = g.Count(),
                Percentage = (decimal)g.Count() / totalBookingsCount * 100
            })
            .OrderByDescending(b => b.Count)
            .ToList();

        // Top Flights - only flights with revenue > 0, limited to top 3
        var topFlights = flightsInRange
            .Select(flight =>
            {
                var flightBookings = bookings
                    .Where(b => b.FlightId == flight.Id && b.Status != BookingStatus.Cancelled)
                    .ToList();

                var flightTransactions = transactions
                    .Where(pt => flightBookings.Any(b => b.Id == pt.BookingId) && 
                                pt.Status == PaymentTransactionStatus.Succeeded && 
                                pt.TransactionType == PaymentTransactionType.Payment)
                    .ToList();

                var revenue = flightTransactions.Sum(pt => (long?)pt.AmountCents ?? 0) / 100.0m;

                return new TopFlightDto
                {
                    FlightNumber = flight.FlightNumber,
                    Route = flight.TripType == TripType.RoundTrip 
                        ? $"{flight.DepartureAirport?.Code ?? flight.RouteFrom} ↔ {flight.ArrivalAirport?.Code ?? flight.RouteTo}"
                        : $"{flight.DepartureAirport?.Code ?? flight.RouteFrom} → {flight.ArrivalAirport?.Code ?? flight.RouteTo}",
                    BookingCount = flightBookings.Count,
                    Revenue = revenue
                };
            })
            .Where(f => f.Revenue > 0) // Only flights with actual revenue
            .OrderByDescending(f => f.Revenue)
            .Take(3) // Limit to top 3
            .ToList();

        // Top Airports - only airports with revenue > 0, limited to top 3
        // Count all flights with bookings (Scheduled, Departed, Completed)
        var qualifyingFlights = flightsInRange
            .Where(f => f.Status == FlightStatus.Scheduled || 
                       f.Status == FlightStatus.Departed || 
                       f.Status == FlightStatus.Completed)
            .ToList();
            
        var airportUsage = new HashSet<int>();
        var airportStats = new Dictionary<int, (int flights, int passengers, long revenue)>();

        // Collect all airports used by qualifying flights
        foreach (var flight in qualifyingFlights)
        {
            airportUsage.Add(flight.DepartureAirportId);
            airportUsage.Add(flight.ArrivalAirportId);
        }

        // Initialize stats for all used airports
        foreach (var airportId in airportUsage)
        {
            airportStats[airportId] = (0, 0, 0);
        }

        // Calculate stats from non-cancelled bookings for qualifying flights only
        foreach (var booking in bookings.Where(b => b.Status != BookingStatus.Cancelled && b.Flight != null))
        {
            var flight = booking.Flight;
            
            // Only count if the flight is Scheduled, Departed or Completed
            if (flight.Status != FlightStatus.Scheduled && 
                flight.Status != FlightStatus.Departed && 
                flight.Status != FlightStatus.Completed) 
                continue;
            
            // Only count if flight is in our date range
            if (!flightsInRange.Any(f => f.Id == flight.Id)) 
                continue;

            var bookingTransactions = transactions
                .Where(pt => pt.BookingId == booking.Id && 
                            pt.Status == PaymentTransactionStatus.Succeeded && 
                            pt.TransactionType == PaymentTransactionType.Payment)
                .Sum(pt => (long?)pt.AmountCents) ?? 0;

            // Departure airport
            if (airportStats.ContainsKey(flight.DepartureAirportId))
            {
                var depStats = airportStats[flight.DepartureAirportId];
                airportStats[flight.DepartureAirportId] = (
                    depStats.flights + 1,
                    depStats.passengers + booking.PassengerCount,
                    depStats.revenue + bookingTransactions
                );
            }

            // Arrival airport
            if (airportStats.ContainsKey(flight.ArrivalAirportId))
            {
                var arrStats = airportStats[flight.ArrivalAirportId];
                airportStats[flight.ArrivalAirportId] = (
                    arrStats.flights + 1,
                    arrStats.passengers + booking.PassengerCount,
                    arrStats.revenue + bookingTransactions
                );
            }
        }

        var topAirports = allAirports
            .Where(a => airportStats.ContainsKey(a.Id))
            .Select(a =>
            {
                var stats = airportStats[a.Id];
                return new TopAirportDto
                {
                    AirportCode = a.Code,
                    AirportName = a.NameEn, // Default to English, frontend can request localized version
                    FlightCount = stats.flights,
                    PassengerCount = stats.passengers,
                    Revenue = stats.revenue / 100.0m // Convert cents to dollars
                };
            })
            .Where(a => a.Revenue > 0) // Only airports with actual revenue
            .OrderByDescending(a => a.Revenue)
            .Take(3) // Limit to top 3
            .ToList();

        return new AdminReportsResponse
        {
            BookingReport = bookingReport,
            RevenueReport = revenueReport,
            FlightReport = flightReport,
            PassengerReport = passengerReport,
            AirportReport = airportReport,
            AircraftReport = aircraftReport,
            RevenueByMonth = revenueByMonth,
            BookingsByStatus = bookingsByStatus,
            TopFlights = topFlights,
            TopAirports = topAirports,
            GeneratedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Gets all admin settings (profile, system settings, reservation rules).
    /// </summary>
    public async Task<AdminSettingsResponse> GetSettingsAsync(
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        // Get admin user profile
        var adminUser = await _userManager.FindByIdAsync(adminUserId);
        if (adminUser == null)
        {
            throw new KeyNotFoundException($"Admin user with ID {adminUserId} not found.");
        }

        // Get system settings (will create if not exists)
        var systemSettings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);
        
        // Ensure systemSettings is not null (defensive programming)
        if (systemSettings == null)
        {
            throw new InvalidOperationException("Failed to retrieve or create system settings.");
        }

        return new AdminSettingsResponse
        {
            Profile = new AdminProfileDto
            {
                FirstName = adminUser.FirstName ?? string.Empty,
                LastName = adminUser.LastName ?? string.Empty,
                Email = adminUser.Email ?? string.Empty,
                Phone = adminUser.PhoneNumber
            },
            System = new SystemSettingsDto
            {
                DefaultLanguage = systemSettings.DefaultLanguage ?? "en",
                DefaultCurrency = systemSettings.DefaultCurrency ?? "USD",
                DefaultTimezone = systemSettings.DefaultTimezone ?? "UTC"
            },
            ReservationRules = new ReservationRulesDto
            {
                RefundOver7Days = systemSettings.RefundOver7Days,
                Refund24hTo7d = systemSettings.Refund24hTo7d,
                Refund3hTo24h = systemSettings.Refund3hTo24h
                // NOTE: Cancellation settings removed - now using fixed rules
            }
        };
    }

    /// <summary>
    /// Updates admin profile information.
    /// </summary>
    public async Task UpdateProfileAsync(
        string adminUserId,
        AdminProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        // Find admin user
        var adminUser = await _userManager.FindByIdAsync(adminUserId);
        if (adminUser == null)
        {
            throw new KeyNotFoundException($"Admin user with ID {adminUserId} not found.");
        }

        // Check if email is being changed and if it's already in use
        if (!adminUser.Email!.Equals(request.Email, StringComparison.OrdinalIgnoreCase))
        {
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null && existingUser.Id != adminUserId)
            {
                throw new InvalidOperationException("Email address is already in use.");
            }

            adminUser.Email = request.Email;
            adminUser.UserName = request.Email;
            adminUser.NormalizedEmail = request.Email.ToUpperInvariant();
            adminUser.NormalizedUserName = request.Email.ToUpperInvariant();
        }

        // Check if phone is being changed and if it's already in use
        if (!string.IsNullOrWhiteSpace(request.Phone) && 
            !string.Equals(adminUser.PhoneNumber, request.Phone, StringComparison.OrdinalIgnoreCase))
        {
            var existingUserWithPhone = await _userManager.Users
                .FirstOrDefaultAsync(u => u.PhoneNumber == request.Phone && u.Id != adminUserId, cancellationToken);
            
            if (existingUserWithPhone != null)
            {
                throw new InvalidOperationException("Phone number is already in use.");
            }
        }

        // Update profile fields
        adminUser.FirstName = request.FirstName;
        adminUser.LastName = request.LastName;
        adminUser.PhoneNumber = request.Phone;

        var result = await _userManager.UpdateAsync(adminUser);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to update profile: {errors}");
        }
    }

    /// <summary>
    /// Checks if an email is available for the admin user (not used by another user).
    /// </summary>
    public async Task<bool> IsEmailAvailableAsync(string email, string currentUserId)
    {
        var existingUser = await _userManager.FindByEmailAsync(email);
        // Email is available if no user has it, or if the current user has it
        return existingUser == null || existingUser.Id == currentUserId;
    }

    /// <summary>
    /// Checks if a phone number is available for the admin user (not used by another user).
    /// </summary>
    public async Task<bool> IsPhoneAvailableAsync(string phone, string currentUserId)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return true; // Empty phone is always available
        }

        var existingUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone);
        
        // Phone is available if no user has it, or if the current user has it
        return existingUser == null || existingUser.Id == currentUserId;
    }

    /// <summary>
    /// Changes admin password.
    /// </summary>
    public async Task ChangePasswordAsync(
        string adminUserId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        // Find admin user
        var adminUser = await _userManager.FindByIdAsync(adminUserId);
        if (adminUser == null)
        {
            throw new KeyNotFoundException($"Admin user with ID {adminUserId} not found.");
        }

        // Verify current password
        var isCurrentPasswordCorrect = await _userManager.CheckPasswordAsync(adminUser, request.CurrentPassword);
        if (!isCurrentPasswordCorrect)
        {
            throw new InvalidOperationException("Current password is incorrect.");
        }

        // Change password
        var result = await _userManager.ChangePasswordAsync(adminUser, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to change password: {errors}");
        }
    }

    /// <summary>
    /// Updates system default settings (language, currency, timezone).
    /// </summary>
    public async Task UpdateSystemSettingsAsync(
        SystemSettingsDto request,
        CancellationToken cancellationToken = default)
    {
        var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);

        settings.DefaultLanguage = request.DefaultLanguage;
        settings.DefaultCurrency = request.DefaultCurrency;
        settings.DefaultTimezone = request.DefaultTimezone;
        settings.UpdatedAt = DateTime.UtcNow;

        _systemSettingsRepository.Update(settings);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Updates reservation cancellation and refund rules.
    /// </summary>
    public async Task UpdateReservationRulesAsync(
        ReservationRulesDto request,
        CancellationToken cancellationToken = default)
    {
        var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);

        settings.RefundOver7Days = request.RefundOver7Days;
        settings.Refund24hTo7d = request.Refund24hTo7d;
        settings.Refund3hTo24h = request.Refund3hTo24h;
        // NOTE: Cancellation settings are no longer configurable - using fixed rules
        settings.UpdatedAt = DateTime.UtcNow;

        _systemSettingsRepository.Update(settings);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
