using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.Services;

/// <summary>
/// Implements ISeatRealtimeService.
/// Uses ISeatBroadcaster (resolved from SignalRSeatBroadcaster in the API project)
/// to decouple Infrastructure from the SeatHub type.
///
/// IMPORTANT — SeatCode is a computed property on the Seat entity and is
/// intentionally NOT mapped to a database column (see SeatConfiguration.Ignore).
/// All EF queries must therefore filter on the underlying (Row, Letter) columns
/// instead of SeatCode. Use ParseSeatCode() to split a code like "28D" into
/// (row: 28, letter: "D") before building LINQ Where clauses.
/// </summary>
public sealed class SeatRealtimeService : ISeatRealtimeService
{
    private readonly AppDbContext                  _db;
    private readonly ISeatBroadcaster              _broadcaster;
    private readonly ILogger<SeatRealtimeService>  _logger;
    private readonly int                           _holdMinutes;

    private static readonly SemaphoreSlim _gate = new(1, 1);

    public SeatRealtimeService(
        AppDbContext                  db,
        ISeatBroadcaster              broadcaster,
        IConfiguration                config,
        ILogger<SeatRealtimeService>  logger)
    {
        _db          = db;
        _broadcaster = broadcaster;
        _logger      = logger;
        _holdMinutes = config.GetValue<int>("SeatHold:HoldMinutes", 10);
    }

    // ── HoldSeat ─────────────────────────────────────────────────────

    public async Task<HoldResult> HoldSeatAsync(
        int flightId, string seatCode, string userId, string connectionId,
        CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            await ExpireHoldsAsync(flightId, ct);

            // SeatCode is computed — query by (Row, Letter) instead
            if (!TryParseSeatCode(seatCode, out var row, out var letter))
                return new HoldResult(false, $"Invalid seat code format: {seatCode}");

            var seat = await _db.Seats.FirstOrDefaultAsync(
                s => s.FlightId == flightId
                  && s.Row      == row
                  && s.Letter   == letter, ct);

            if (seat is null)
                return new HoldResult(false, $"Seat {seatCode} not found on flight {flightId}.");

            if (seat.Status != SeatStatus.Available)
                return new HoldResult(false, $"Seat {seatCode} is not available ({seat.Status}).");

            seat.Status = SeatStatus.Pending;

            _db.SeatHolds.Add(new SeatHold
            {
                FlightId     = flightId,
                SeatId       = seat.Id,
                SeatCode     = seatCode,          // stored column on SeatHold — fine
                UserId       = userId,
                ConnectionId = connectionId,
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_holdMinutes)
            });

            await _db.SaveChangesAsync(ct);
            await _broadcaster.BroadcastSeatStatusAsync(flightId, seatCode, "pending", ct);
            _logger.LogInformation("Hold: {Code} flight={F} user={U}", seatCode, flightId, userId);

            return new HoldResult(true, "Seat held.", seatCode);
        }
        finally { _gate.Release(); }
    }

    // ── ReleaseHold ──────────────────────────────────────────────────

    public async Task ReleaseHoldAsync(
        int flightId, string seatCode, string userId,
        CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            // SeatHold.SeatCode IS a stored column — this query is fine
            var hold = await _db.SeatHolds.FirstOrDefaultAsync(
                h => h.FlightId == flightId
                  && h.SeatCode  == seatCode
                  && h.UserId    == userId
                  && !h.IsConfirmed, ct);

            if (hold is not null) await ReleaseSingleHoldAsync(hold, ct);
        }
        finally { _gate.Release(); }
    }

    public async Task ReleaseAllHoldsForConnectionAsync(
        string connectionId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var holds = await _db.SeatHolds
                .Where(h => h.ConnectionId == connectionId && !h.IsConfirmed)
                .ToListAsync(ct);

            foreach (var hold in holds) await ReleaseSingleHoldAsync(hold, ct);
        }
        finally { _gate.Release(); }
    }

    // ── ConfirmHolds ─────────────────────────────────────────────────

    public async Task ConfirmHoldsAsync(
        int flightId, int bookingId,
        IEnumerable<string> seatCodes, string userId,
        CancellationToken ct = default)
    {
        var codes = seatCodes.ToList();

        // SeatHold.SeatCode is a stored column — safe in LINQ
        var holds = await _db.SeatHolds
            .Where(h => h.FlightId == flightId
                     && h.UserId   == userId
                     && codes.Contains(h.SeatCode)
                     && !h.IsConfirmed)
            .ToListAsync(ct);

        // Seat.SeatCode is computed — parse each code and query by (Row, Letter)
        var parsedCodes = codes
            .Select(c => TryParseSeatCode(c, out var r, out var l)
                         ? (code: c, row: r, letter: l, ok: true)
                         : (code: c, row: 0, letter: "", ok: false))
            .Where(x => x.ok)
            .ToList();

        var seats = new List<Seat>();
        foreach (var p in parsedCodes)
        {
            var seat = await _db.Seats.FirstOrDefaultAsync(
                s => s.FlightId == flightId
                  && s.Row      == p.row
                  && s.Letter   == p.letter, ct);
            if (seat is not null) seats.Add(seat);
        }

        foreach (var seat in seats)
        {
            seat.Status = SeatStatus.Reserved;
            _db.SeatReservations.Add(new SeatReservation
            {
                FlightId    = flightId,
                BookingId   = bookingId,
                SeatId      = seat.Id,
                SeatCode    = seat.SeatCode,     // computed property read in-memory — fine
                CabinClass  = seat.CabinClass,
                SeatType    = seat.SeatType,
                SeatPrice   = seat.ExtraPrice,
                IsConfirmed = true
            });
        }

        foreach (var hold in holds) hold.IsConfirmed = true;
        await _db.SaveChangesAsync(ct);

        foreach (var code in codes)
            await _broadcaster.BroadcastSeatStatusAsync(flightId, code, "reserved", ct);
    }

    // ── ExpireAllHolds (global sweep) ────────────────────────────────

    public async Task ExpireAllHoldsAsync(CancellationToken ct = default)
    {
        // Use a short-lived gate to prevent concurrent sweeps if the timer
        // fires while a previous sweep is still running.
        if (!await _gate.WaitAsync(0, ct)) return;  // skip if already busy
        try
        {
            var now = DateTime.UtcNow;
            var expired = await _db.SeatHolds
                .Where(h => !h.IsConfirmed && h.ExpiresAtUtc <= now)
                .ToListAsync(ct);

            if (expired.Count == 0) return;

            foreach (var hold in expired)
            {
                var seat = await _db.Seats.FindAsync([hold.SeatId], ct);
                if (seat?.Status == SeatStatus.Pending)
                    seat.Status = SeatStatus.Available;

                _db.SeatHolds.Remove(hold);
            }

            await _db.SaveChangesAsync(ct);

            // Broadcast each released seat so connected clients update instantly
            foreach (var hold in expired)
            {
                await _broadcaster.BroadcastSeatStatusAsync(
                    hold.FlightId, hold.SeatCode, "available", ct);

                _logger.LogInformation(
                    "SeatHold expired: {Code} flight={F} userId={U}",
                    hold.SeatCode, hold.FlightId, hold.UserId);
            }

            _logger.LogInformation(
                "SeatHoldCleanup: expired {Count} hold(s).", expired.Count);
        }
        finally { _gate.Release(); }
    }

    public async Task<IEnumerable<SeatStatusDto>> GetSeatMapAsync(
        int flightId, string cabinClass,
        CancellationToken ct = default)
    {
        await ExpireHoldsAsync(flightId, ct);

        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""), ignoreCase: true, out var cc))
            return [];

        var seats = await _db.Seats
            .Where(s => s.FlightId == flightId && s.CabinClass == cc)
            .OrderBy(s => s.Row).ThenBy(s => s.Letter)
            .ToListAsync(ct);

        // SeatCode is computed — read in-memory after materialisation
        return seats.Select(s => new SeatStatusDto(
            s.SeatCode, s.Row, s.Letter,
            s.CabinClass.ToString(), s.SeatType.ToString(),
            StatusLabel(s.Status), s.ExtraPrice));
    }

    // ── Private helpers ───────────────────────────────────────────────

    private async Task ReleaseSingleHoldAsync(SeatHold hold, CancellationToken ct)
    {
        // Seat is already identified by its PK — FindAsync uses the PK index
        var seat = await _db.Seats.FindAsync([hold.SeatId], ct);
        if (seat?.Status == SeatStatus.Pending)
            seat.Status = SeatStatus.Available;

        _db.SeatHolds.Remove(hold);
        await _db.SaveChangesAsync(ct);

        await _broadcaster.BroadcastSeatStatusAsync(hold.FlightId, hold.SeatCode, "available", ct);
    }

    private async Task ExpireHoldsAsync(int flightId, CancellationToken ct)
    {
        var now     = DateTime.UtcNow;
        var expired = await _db.SeatHolds
            .Where(h => h.FlightId == flightId && !h.IsConfirmed && h.ExpiresAtUtc <= now)
            .ToListAsync(ct);

        foreach (var h in expired)
        {
            var seat = await _db.Seats.FindAsync([h.SeatId], ct);
            if (seat?.Status == SeatStatus.Pending)
                seat.Status = SeatStatus.Available;
            _db.SeatHolds.Remove(h);
            await _broadcaster.BroadcastSeatStatusAsync(flightId, h.SeatCode, "available", ct);
        }

        if (expired.Count > 0) await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Splits a seat code like "28D" or "3C" into (row, letter).
    /// Format: one or more digits followed by exactly one uppercase letter.
    /// </summary>
    private static bool TryParseSeatCode(string code, out int row, out string letter)
    {
        row    = 0;
        letter = string.Empty;

        if (string.IsNullOrWhiteSpace(code)) return false;

        // Find the boundary between the numeric prefix and the letter suffix
        int i = 0;
        while (i < code.Length && char.IsDigit(code[i])) i++;

        if (i == 0 || i >= code.Length) return false;

        var rowStr    = code[..i];
        var letterStr = code[i..].ToUpperInvariant();

        if (!int.TryParse(rowStr, out row)) return false;
        if (letterStr.Length != 1)         return false;

        letter = letterStr;
        return true;
    }

    private static string StatusLabel(SeatStatus s) => s switch
    {
        SeatStatus.Available => "available",
        SeatStatus.Pending   => "pending",
        SeatStatus.Reserved  => "reserved",
        SeatStatus.Occupied  => "occupied",
        SeatStatus.Confirmed => "reserved",
        _                    => "available"
    };
}
