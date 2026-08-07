using Eiphorus.Application.DTOs.Admin;
using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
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

            // Get flight number from navigation property
            string flightNumber = booking.Flight?.FlightNumber ?? "-";

            result.Add(new AdminBookingListItemResponse
            {
                BookingReference = booking.BookingReference,
                OwnerFullName = ownerFullName,
                PassengerCount = booking.PassengerCount,
                FlightNumber = flightNumber,
                Status = booking.Status.ToString(),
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
        // Get booking with all related entities
        var bookings = await _bookingRepository.GetAllWithDetailsAsync(cancellationToken);
        var booking = bookings.FirstOrDefault(b => b.BookingReference == bookingReference);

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
        DateTime? checkInTime = booking.Status == BookingStatus.CheckedIn 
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
            SeatReservationCount = booking.SeatReservations?.Count ?? 0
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

        booking.Status = BookingStatus.Cancelled;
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
        }

        _bookingRepository.Update(booking);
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
            // Determine user status (for now, just use "Registered" - can be enhanced later with online status)
            string status = "Registered";

            result.Add(new AdminUserListItemResponse
            {
                Id = user.Id,
                FullName = $"{user.FirstName} {user.LastName}",
                ParticipantNumber = user.ParticipantNumber,
                Email = user.Email ?? "-",
                PhoneNumber = user.PhoneNumber ?? "-",
                Status = status,
                BirthDate = user.BirthDate != default ? user.BirthDate.ToString("yyyy-MM-dd") : null,
                Gender = user.Gender.ToString(),
                CitizenshipCountryCode = user.CitizenshipCountryCode,
                DocumentType = user.DocumentType.ToString(),
                DocumentNumber = user.DocumentNumber,
                ExpiryDate = user.ExpiryDate != default ? user.ExpiryDate.ToString("yyyy-MM-dd") : null,
                CreatedAt = user.CreatedAt
            });
        }

        return result;
    }

    /// <summary>
    /// Deletes a user account (admin only).
    /// Prevents deletion of admin account.
    /// </summary>
    public async Task DeleteUserAccountAsync(string userId, CancellationToken cancellationToken = default)
    {
        // Find the user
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

        // Delete the user (this will also delete related data due to cascade delete)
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
            // Derive arrival date: if stored arrival time is earlier than departure, the flight crosses midnight.
            string arrivalTime = flight.ArrivalTime.ToString("HH:mm");
            var arrivalDateOnly = flight.ArrivalTime < flight.DepartureTime
                ? flight.FlightDate.AddDays(1)
                : flight.FlightDate;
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

            // Extract manufacturer from model name
            string manufacturer = ExtractManufacturer(aircraft.Model);

            result.Add(new AdminAircraftListItemResponse
            {
                Id = aircraft.Id,
                Model = aircraft.Model,
                Manufacturer = manufacturer,
                TotalCapacity = totalCapacity,
                TotalFlights = totalFlights,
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
        
        // Get all flights to count usage
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);

        var result = new List<AdminAirportListItemResponse>();

        foreach (var airport in airports)
        {
            // Count flights using this airport (departure or arrival)
            int flightCount = allFlights.Count(f => 
                f.DepartureAirportId == airport.Id || 
                f.ArrivalAirportId == airport.Id);

            // Determine if airport is active (has flights)
            bool isActive = flightCount > 0;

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
                IsActive = isActive
            });
        }

        return result;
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
    /// Prevents deletion if airport is currently used by flights.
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

        // Check if airport is used by any flights
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
        bool isInUse = allFlights.Any(f => 
            f.DepartureAirportId == id || 
            f.ArrivalAirportId == id);

        if (isInUse)
        {
            throw new InvalidOperationException("Cannot delete airport that is currently used by flights.");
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
            .Where(f => f.FlightDate >= dateFromOnly && f.FlightDate <= dateToOnly)
            .ToList();

        // Get all payment transactions for filtered bookings
        var allTransactions = await _paymentTransactionRepository.GetAllAsync(cancellationToken);
        var bookingIds = bookings.Select(b => b.Id).ToHashSet();
        var transactions = allTransactions
            .Where(pt => bookingIds.Contains(pt.BookingId))
            .ToList();

        // Booking Report
        var bookingReport = new BookingReportDto
        {
            TotalBookings = bookings.Count,
            ConfirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed),
            CheckedInBookings = bookings.Count(b => b.Status == BookingStatus.CheckedIn),
            CancelledBookings = bookings.Count(b => b.Status == BookingStatus.Cancelled),
            PendingBookings = bookings.Count(b => b.Status == BookingStatus.Pending)
        };

        // Revenue Report - use PaymentTransactionStatus and AmountCents
        var successfulPayments = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Payment)
            .Sum(pt => (long?)pt.AmountCents) ?? 0;

        var refunds = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Refund)
            .Sum(pt => (long?)pt.AmountCents) ?? 0;

        var revenueReport = new RevenueReportDto
        {
            TotalIncome = successfulPayments / 100.0m, // Convert cents to dollars
            TotalRefunds = refunds / 100.0m,
            CurrentBalance = (successfulPayments - refunds) / 100.0m
        };

        // Flight Report - use allFlights (same source as Dashboard) for consistent totals
        var flightReport = new FlightReportDto
        {
            TotalFlights = allFlights.Count(),
            ScheduledFlights = allFlights.Count(f => f.Status == FlightStatus.Scheduled),
            CompletedFlights = allFlights.Count(f => f.Status == FlightStatus.Completed),
            CancelledFlights = allFlights.Count(f => f.Status == FlightStatus.Cancelled),
            DelayedFlights = allFlights.Count(f => f.Status == FlightStatus.Delayed)
        };

        // Passenger Report
        var totalPassengers = bookings
            .Where(b => b.Status != BookingStatus.Cancelled)
            .Sum(b => b.PassengerCount);

        var checkedInPassengers = bookings
            .Where(b => b.Status == BookingStatus.CheckedIn)
            .Sum(b => b.PassengerCount);

        var passengerReport = new PassengerReportDto
        {
            TotalPassengers = totalPassengers,
            CheckedInPassengers = checkedInPassengers,
            PendingPassengers = totalPassengers - checkedInPassengers
        };

        // Airport Report - use ALL flights (not date-filtered) to determine active airports
        var allAirports = await _airportRepository.GetAllAsync(cancellationToken);
        var activeAirportsCount = allAirports.Count(a => 
            allFlights.Any(f => f.DepartureAirportId == a.Id || f.ArrivalAirportId == a.Id));
        var airportReport = new AirportReportDto
        {
            TotalAirports = allAirports.Count(),
            ActiveAirports = activeAirportsCount
        };

        // Aircraft Report - use ALL flights (not date-filtered) to determine active aircraft
        var allAircraft = await _aircraftRepository.GetAllAsync(cancellationToken);
        var activeAircraftCount = allAircraft.Count(a => allFlights.Any(f => f.AircraftId == a.Id));
        var aircraftReport = new AircraftReportDto
        {
            TotalAircraft = allAircraft.Count(),
            ActiveAircraft = activeAircraftCount
        };

        // Revenue by Month
        var revenueByMonth = transactions
            .Where(pt => pt.Status == PaymentTransactionStatus.Succeeded && 
                        pt.TransactionType == PaymentTransactionType.Payment)
            .GroupBy(pt => new { pt.CreatedAt.Year, pt.CreatedAt.Month })
            .Select(g => new MonthlyRevenueDto
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                MonthName = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                Revenue = g.Sum(pt => (long?)pt.AmountCents ?? 0) / 100.0m, // Convert cents to dollars
                BookingCount = g.Select(pt => pt.BookingId).Distinct().Count()
            })
            .OrderBy(m => m.Year)
            .ThenBy(m => m.Month)
            .ToList();

        // Bookings by Status
        var totalBookingsCount = bookings.Count > 0 ? bookings.Count : 1;
        var bookingsByStatus = bookings
            .GroupBy(b => b.Status)
            .Select(g => new BookingStatusCountDto
            {
                Status = g.Key.ToString(),
                Count = g.Count(),
                Percentage = (decimal)g.Count() / totalBookingsCount * 100
            })
            .OrderByDescending(b => b.Count)
            .ToList();

        // Top Flights - use bookings with their flight data
        var flightIdToBookings = bookings
            .Where(b => b.Status != BookingStatus.Cancelled && b.Flight != null)
            .GroupBy(b => b.FlightId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var topFlights = flightIdToBookings
            .Select(kvp =>
            {
                var flightId = kvp.Key;
                var flightBookings = kvp.Value;
                var flight = flightBookings.FirstOrDefault()?.Flight;
                
                if (flight == null) return null;

                var flightTransactions = transactions
                    .Where(pt => flightBookings.Any(b => b.Id == pt.BookingId) && 
                                pt.Status == PaymentTransactionStatus.Succeeded && 
                                pt.TransactionType == PaymentTransactionType.Payment)
                    .ToList();

                return new TopFlightDto
                {
                    FlightNumber = flight.FlightNumber,
                    Route = $"{flight.DepartureAirport?.Code ?? flight.RouteFrom} → {flight.ArrivalAirport?.Code ?? flight.RouteTo}",
                    BookingCount = flightBookings.Count,
                    Revenue = flightTransactions.Sum(pt => (long?)pt.AmountCents ?? 0) / 100.0m
                };
            })
            .Where(f => f != null)
            .OrderByDescending(f => f.Revenue)
            .Take(10)
            .ToList();

        // Top Airports - use bookings with their flight data
        var airportStats = new Dictionary<int, (int flights, int passengers, long revenue)>();

        foreach (var booking in bookings.Where(b => b.Status != BookingStatus.Cancelled && b.Flight != null))
        {
            var flight = booking.Flight;
            var bookingTransactions = transactions
                .Where(pt => pt.BookingId == booking.Id && 
                            pt.Status == PaymentTransactionStatus.Succeeded && 
                            pt.TransactionType == PaymentTransactionType.Payment)
                .Sum(pt => (long?)pt.AmountCents) ?? 0;

            // Departure airport
            if (!airportStats.ContainsKey(flight.DepartureAirportId))
                airportStats[flight.DepartureAirportId] = (0, 0, 0);
            
            var depStats = airportStats[flight.DepartureAirportId];
            airportStats[flight.DepartureAirportId] = (
                depStats.flights + 1,
                depStats.passengers + booking.PassengerCount,
                depStats.revenue + bookingTransactions
            );

            // Arrival airport
            if (!airportStats.ContainsKey(flight.ArrivalAirportId))
                airportStats[flight.ArrivalAirportId] = (0, 0, 0);
            
            var arrStats = airportStats[flight.ArrivalAirportId];
            airportStats[flight.ArrivalAirportId] = (
                arrStats.flights + 1,
                arrStats.passengers + booking.PassengerCount,
                arrStats.revenue + bookingTransactions
            );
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
            .OrderByDescending(a => a.Revenue)
            .Take(10)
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
                Refund3hTo24h = systemSettings.Refund3hTo24h,
                AllowCancellationUnder3h = systemSettings.AllowCancellationUnder3h,
                AllowCancellationAfterCheckin = systemSettings.AllowCancellationAfterCheckin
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
        settings.AllowCancellationUnder3h = request.AllowCancellationUnder3h;
        settings.AllowCancellationAfterCheckin = request.AllowCancellationAfterCheckin;
        settings.UpdatedAt = DateTime.UtcNow;

        _systemSettingsRepository.Update(settings);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
