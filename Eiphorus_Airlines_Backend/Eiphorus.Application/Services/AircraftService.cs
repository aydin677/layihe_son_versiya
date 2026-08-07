using System.Text.Json;
using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Application.Services;

/// <summary>
/// Uçak modeli ve kabin konfigürasyonu servis implementasyonu.
/// AircraftCabin JSON sütunlarını parse ederek DTO'ya dönüştürür.
/// </summary>
public class AircraftService : IAircraftService
{
    private readonly IRepository<Aircraft> _aircraftRepository;
    private readonly IRepository<Flight> _flightRepository;
    private readonly IRepository<Seat> _seatRepository;
    private readonly IUnitOfWork _unitOfWork;

    // Seat pricing constants (matching SeatSeedingService)
    private const decimal WindowPrice = 15m;
    private const decimal AislePrice = 10m;
    private const decimal MiddlePrice = 0m;

    public AircraftService(
        IRepository<Aircraft> aircraftRepository,
        IRepository<Flight> flightRepository,
        IRepository<Seat> seatRepository,
        IUnitOfWork unitOfWork)
    {
        _aircraftRepository = aircraftRepository;
        _flightRepository = flightRepository;
        _seatRepository = seatRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<AircraftResponse>> GetAllAircraftsAsync(
        CancellationToken cancellationToken = default)
    {
        var aircrafts = await _aircraftRepository.GetAllAsync(cancellationToken);
        return aircrafts.Select(ToResponse);
    }

    public async Task<AircraftResponse?> GetAircraftByModelAsync(
        string model,
        CancellationToken cancellationToken = default)
    {
        var all = await _aircraftRepository.FindAsync(
            a => a.Model.ToLower().Replace(" ", "-") == model.ToLower(),
            cancellationToken);

        var aircraft = all.FirstOrDefault();
        return aircraft is null ? null : ToResponse(aircraft);
    }

    public async Task<AircraftResponse?> GetAircraftByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        return aircraft is null ? null : ToResponse(aircraft);
    }

    public async Task<AircraftResponse> CreateAircraftAsync(
        CreateAircraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var aircraft = new Aircraft
        {
            Model = request.Model,
            Cabins = new List<AircraftCabin>()
        };

        // Add cabins with proper relationship
        foreach (var cabinDto in request.Cabins)
        {
            var cabin = new AircraftCabin
            {
                Aircraft = aircraft, // Set navigation property
                CabinClass = Enum.Parse<CabinClass>(cabinDto.CabinClass, ignoreCase: true),
                Layout = cabinDto.Layout,
                Rows = cabinDto.Rows,
                SeatLettersJson = JsonSerializer.Serialize(cabinDto.SeatLetters),
                WindowSeatsJson = JsonSerializer.Serialize(cabinDto.WindowSeats),
                AisleSeatsJson = JsonSerializer.Serialize(cabinDto.AisleSeats),
                MiddleSeatsJson = JsonSerializer.Serialize(cabinDto.MiddleSeats)
            };
            aircraft.Cabins.Add(cabin);
        }

        await _aircraftRepository.AddAsync(aircraft, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        // Reload with cabins included
        var created = await _aircraftRepository.GetByIdAsync(aircraft.Id, cancellationToken);
        return ToResponse(created!);
    }

    public async Task<AircraftResponse> UpdateAircraftAsync(
        int id,
        UpdateAircraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        if (aircraft is null)
            throw new InvalidOperationException($"Aircraft with ID {id} not found.");

        // Check if aircraft has bookings (not just flights)
        var usage = await CheckAircraftUsageAsync(id, cancellationToken);
        
        // Begin transaction for atomic update
        using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Update model (always allowed)
            aircraft.Model = request.Model;

            // Check if seat configuration is being changed
            bool seatConfigChanged = HasSeatConfigurationChanged(aircraft, request);

            // Only block seat changes if bookings exist
            // Allow seat changes if aircraft is assigned to flights but has zero bookings
            if (seatConfigChanged && usage.BookingCount > 0)
            {
                throw new InvalidOperationException(
                    $"Cannot modify seat layout or cabin configuration. This aircraft has {usage.BookingCount} existing booking(s). " +
                    "Changing seat configuration would compromise historical reservation data integrity.");
            }

            if (seatConfigChanged)
            {
                // Remove existing cabins
                foreach (var cabin in aircraft.Cabins.ToList())
                {
                    aircraft.Cabins.Remove(cabin);
                }

                // Add new cabins
                foreach (var cabinDto in request.Cabins)
                {
                    var cabin = new AircraftCabin
                    {
                        Aircraft = aircraft,
                        CabinClass = Enum.Parse<CabinClass>(cabinDto.CabinClass, ignoreCase: true),
                        Layout = cabinDto.Layout,
                        Rows = cabinDto.Rows,
                        SeatLettersJson = JsonSerializer.Serialize(cabinDto.SeatLetters),
                        WindowSeatsJson = JsonSerializer.Serialize(cabinDto.WindowSeats),
                        AisleSeatsJson = JsonSerializer.Serialize(cabinDto.AisleSeats),
                        MiddleSeatsJson = JsonSerializer.Serialize(cabinDto.MiddleSeats)
                    };
                    aircraft.Cabins.Add(cabin);
                }

                // Synchronize all reservation-free flights using this aircraft
                await SynchronizeAircraftFlightsAsync(aircraft, cancellationToken);
            }

            _aircraftRepository.Update(aircraft);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            // Reload with cabins included
            var updated = await _aircraftRepository.GetByIdAsync(aircraft.Id, cancellationToken);
            return ToResponse(updated!);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<AircraftUsageResponse> CheckAircraftUsageAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        if (aircraft is null)
            throw new InvalidOperationException($"Aircraft with ID {id} not found.");

        var flightCount = aircraft.Flights.Count + aircraft.FlightSchedules.Count;
        var bookingCount = aircraft.Flights.SelectMany(f => f.Bookings).Count();

        return new AircraftUsageResponse
        {
            IsUsed = flightCount > 0,
            CanEditSeats = bookingCount == 0, // Can edit seats ONLY if no bookings exist
            FlightCount = flightCount,
            BookingCount = bookingCount
        };
    }

    public async Task<bool> DeleteAircraftAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        if (aircraft is null)
            return false;

        // Check if aircraft is referenced by any flights
        if (aircraft.Flights.Any() || aircraft.FlightSchedules.Any())
        {
            throw new InvalidOperationException(
                "Cannot delete aircraft that is referenced by flights or flight schedules.");
        }

        _aircraftRepository.Remove(aircraft);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ──────────────────────────────────────────
    // Private mapper
    // ──────────────────────────────────────────
    private static AircraftResponse ToResponse(Aircraft aircraft) => new()
    {
        Id    = aircraft.Id,
        Model = aircraft.Model,
        Cabins = aircraft.Cabins.Select(c => new AircraftCabinDto
        {
            CabinClass  = c.CabinClass.ToString(),
            Layout      = c.Layout,
            Rows        = c.Rows,
            SeatLetters = ParseJson(c.SeatLettersJson),
            WindowSeats = ParseJson(c.WindowSeatsJson),
            AisleSeats  = ParseJson(c.AisleSeatsJson),
            MiddleSeats = ParseJson(c.MiddleSeatsJson)
        }).ToList()
    };

    private static List<string> ParseJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch { return new(); }
    }

    private static bool HasSeatConfigurationChanged(Aircraft aircraft, UpdateAircraftRequest request)
    {
        // Check if number of cabins changed
        if (aircraft.Cabins.Count != request.Cabins.Count)
            return true;

        // Check each cabin for changes
        for (int i = 0; i < aircraft.Cabins.Count; i++)
        {
            var existingCabin = aircraft.Cabins.ElementAt(i);
            var newCabin = request.Cabins[i];

            // Check cabin class
            if (existingCabin.CabinClass.ToString() != newCabin.CabinClass)
                return true;

            // Check layout
            if (existingCabin.Layout != newCabin.Layout)
                return true;

            // Check rows
            if (existingCabin.Rows != newCabin.Rows)
                return true;

            // Check seat letters
            var existingSeatLetters = ParseJson(existingCabin.SeatLettersJson);
            if (!existingSeatLetters.SequenceEqual(newCabin.SeatLetters))
                return true;

            // Check window seats
            var existingWindowSeats = ParseJson(existingCabin.WindowSeatsJson);
            if (!existingWindowSeats.SequenceEqual(newCabin.WindowSeats))
                return true;

            // Check aisle seats
            var existingAisleSeats = ParseJson(existingCabin.AisleSeatsJson);
            if (!existingAisleSeats.SequenceEqual(newCabin.AisleSeats))
                return true;

            // Check middle seats
            var existingMiddleSeats = ParseJson(existingCabin.MiddleSeatsJson);
            if (!existingMiddleSeats.SequenceEqual(newCabin.MiddleSeats))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Synchronizes seat maps for all reservation-free flights using this aircraft.
    /// Regenerates seats for flights with zero bookings.
    /// Preserves seats for flights with existing reservations.
    /// </summary>
    private async Task SynchronizeAircraftFlightsAsync(Aircraft aircraft, CancellationToken cancellationToken)
    {
        // Get all flights using this aircraft
        var flights = await _flightRepository.FindAsync(
            f => f.AircraftId == aircraft.Id,
            cancellationToken);

        foreach (var flight in flights)
        {
            // Reload flight with bookings and seat reservations to check if it has any
            var fullFlight = await _flightRepository.GetByIdAsync(flight.Id, cancellationToken);
            if (fullFlight == null) continue;

            // Check if flight has any bookings or seat reservations
            var hasBookings = fullFlight.Bookings.Any();
            var hasReservations = fullFlight.SeatReservations.Any();

            if (hasBookings || hasReservations)
            {
                // Skip flights with reservations - preserve their original seat map
                continue;
            }

            // Flight has no reservations - regenerate seat map with new aircraft configuration
            await RegenerateFlightSeatsAsync(fullFlight, aircraft, cancellationToken);
        }
    }

    /// <summary>
    /// Regenerates all seats for a specific flight based on updated aircraft configuration.
    /// Deletes all existing seats and creates new ones from aircraft cabin configuration.
    /// </summary>
    private async Task RegenerateFlightSeatsAsync(
        Flight flight,
        Aircraft aircraft,
        CancellationToken cancellationToken)
    {
        // Delete all existing seats for this flight
        var existingSeats = await _seatRepository.FindAsync(
            s => s.FlightId == flight.Id,
            cancellationToken);

        foreach (var seat in existingSeats)
        {
            _seatRepository.Remove(seat);
        }

        // Generate new seats from updated aircraft configuration
        int totalSeats = 0;
        
        foreach (var cabin in aircraft.Cabins)
        {
            if (!HasPrice(flight, cabin.CabinClass))
                continue;

            var letters = ParseJson(cabin.SeatLettersJson);
            var window = ParseJson(cabin.WindowSeatsJson);
            var aisle = ParseJson(cabin.AisleSeatsJson);
            var middle = ParseJson(cabin.MiddleSeatsJson);

            if (letters.Count == 0)
                continue;

            for (int row = 1; row <= cabin.Rows; row++)
            {
                foreach (var letter in letters)
                {
                    var seatType = DetermineSeatType(letter, letters, window, aisle, middle);
                    var price = seatType switch
                    {
                        SeatType.Window => WindowPrice,
                        SeatType.Aisle => AislePrice,
                        _ => MiddlePrice
                    };

                    await _seatRepository.AddAsync(new Seat
                    {
                        FlightId = flight.Id,
                        Row = row,
                        Letter = letter,
                        CabinClass = cabin.CabinClass,
                        SeatType = seatType,
                        Status = SeatStatus.Available,
                        ExtraPrice = price
                    }, cancellationToken);

                    totalSeats++;
                }
            }
        }

        // Update flight total and available seats
        flight.TotalSeats = totalSeats;
        flight.AvailableSeats = totalSeats;
        _flightRepository.Update(flight);
    }

    /// <summary>
    /// Checks if a cabin class has a price set on the flight.
    /// </summary>
    private static bool HasPrice(Flight f, CabinClass cc) => cc switch
    {
        CabinClass.Economy => f.PriceEconomy.HasValue,
        CabinClass.PremiumEconomy => f.PricePremiumEconomy.HasValue,
        CabinClass.Business => f.PriceBusiness.HasValue,
        CabinClass.First => f.PriceFirst.HasValue,
        _ => false
    };

    /// <summary>
    /// Determines seat type based on position and explicit categorization.
    /// </summary>
    private static SeatType DetermineSeatType(
        string letter,
        List<string> all,
        List<string> window,
        List<string> aisle,
        List<string> middle)
    {
        if (window.Contains(letter)) return SeatType.Window;
        if (aisle.Contains(letter)) return SeatType.Aisle;
        if (middle.Contains(letter)) return SeatType.Middle;
        
        // If not explicitly listed, derive from position in the row
        int idx = all.IndexOf(letter);
        if (idx == 0 || idx == all.Count - 1) return SeatType.Window;
        return SeatType.Middle;
    }
}
