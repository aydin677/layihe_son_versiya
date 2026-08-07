using System.Text.Json;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.Services;

/// <summary>
/// Generates Seat rows for every Flight that has no seats yet.
/// Called once at application start-up (see Program.cs).
///
/// Source of truth:
///   - AircraftCabin rows (layout, rows, seat letters, seat types)
///   - Flight rows (flightId, aircraftId, cabinClass prices)
///
/// A seat is generated for every combination of
///   (row number) × (seat letter in cabin)
/// producing codes like 1A, 1B, … 30F for an A320 Economy cabin.
///
/// Seat pricing (ExtraPrice, USD):
///   Window seat  → $15
///   Aisle seat   → $10
///   Middle seat  → $0
/// </summary>
public class SeatSeedingService : ISeatSeedingService
{
    private readonly AppDbContext              _db;
    private readonly ILogger<SeatSeedingService> _logger;

    private const decimal WindowPrice = 15m;
    private const decimal AislePrice  = 10m;
    private const decimal MiddlePrice =  0m;

    public SeatSeedingService(AppDbContext db, ILogger<SeatSeedingService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var flights = await _db.Flights
            .Include(f => f.Aircraft)
                .ThenInclude(a => a.Cabins)
            .ToListAsync(ct);

        int totalSeeded = 0;

        foreach (var flight in flights)
        {
            totalSeeded += await SeedFlightSeatsAsync(flight, ct);
        }

        if (totalSeeded > 0)
        {
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("SeatSeedingService: generated {Count} seats.", totalSeeded);
        }
        else
        {
            _logger.LogInformation("SeatSeedingService: all seats already exist — nothing to seed.");
        }
    }

    /// <summary>
    /// Generates seats for a specific flight based on its aircraft cabin configuration.
    /// Returns the number of seats generated.
    /// </summary>
    public async Task<int> SeedFlightSeatsAsync(Flight flight, CancellationToken ct = default)
    {
        var cabins = flight.Aircraft?.Cabins ?? Enumerable.Empty<AircraftCabin>();

        // Load all existing (CabinClass, Row, Letter) tuples for this flight.
        var existingKeys = await _db.Seats
            .Where(s => s.FlightId == flight.Id)
            .Select(s => new { s.CabinClass, s.Row, s.Letter })
            .ToListAsync(ct);

        var existingSet = existingKeys
            .Select(k => $"{(int)k.CabinClass}:{k.Row}:{k.Letter}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int seededCount = 0;

        foreach (var cabin in cabins)
        {
            if (!HasPrice(flight, cabin.CabinClass)) continue;

            var letters = ParseJson(cabin.SeatLettersJson);
            var window  = ParseJson(cabin.WindowSeatsJson);
            var aisle   = ParseJson(cabin.AisleSeatsJson);
            var middle  = ParseJson(cabin.MiddleSeatsJson);

            if (letters.Count == 0) continue;

            for (int row = 1; row <= cabin.Rows; row++)
            {
                foreach (var letter in letters)
                {
                    var key = $"{(int)cabin.CabinClass}:{row}:{letter}";
                    if (existingSet.Contains(key)) continue;

                    var seatType = DetermineSeatType(letter, letters, window, aisle, middle);
                    var price    = seatType switch
                    {
                        SeatType.Window => WindowPrice,
                        SeatType.Aisle  => AislePrice,
                        _               => MiddlePrice
                    };

                    _db.Seats.Add(new Seat
                    {
                        FlightId   = flight.Id,
                        Row        = row,
                        Letter     = letter,
                        CabinClass = cabin.CabinClass,
                        SeatType   = seatType,
                        Status     = SeatStatus.Available,
                        ExtraPrice = price
                    });

                    existingSet.Add(key);
                    seededCount++;
                }
            }
        }

        return seededCount;
    }

    // ── Helpers ───────────────────────────────────────────────────────

    private static bool HasPrice(Flight f, CabinClass cc) => cc switch
    {
        CabinClass.Economy        => f.PriceEconomy.HasValue,
        CabinClass.PremiumEconomy => f.PricePremiumEconomy.HasValue,
        CabinClass.Business       => f.PriceBusiness.HasValue,
        CabinClass.First          => f.PriceFirst.HasValue,
        _                         => false
    };

    private static SeatType DetermineSeatType(
        string letter,
        List<string> all,
        List<string> window,
        List<string> aisle,
        List<string> middle)
    {
        if (window.Contains(letter)) return SeatType.Window;
        if (aisle.Contains(letter))  return SeatType.Aisle;
        if (middle.Contains(letter)) return SeatType.Middle;
        // If not explicitly listed, derive from position in the row
        int idx = all.IndexOf(letter);
        if (idx == 0 || idx == all.Count - 1) return SeatType.Window;
        return SeatType.Middle;
    }

    private static List<string> ParseJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch { return new(); }
    }
}
