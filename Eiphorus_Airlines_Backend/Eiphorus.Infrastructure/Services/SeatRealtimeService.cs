using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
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
    private readonly IBookingRepository            _bookingRepository;
    private readonly ILogger<SeatRealtimeService>  _logger;
    private readonly int                           _holdMinutes;

    // ── Per-flight concurrency gate ───────────────────────────────────
    // A global SemaphoreSlim(1,1) serialises every hold/release across ALL
    // flights, which is unnecessarily strict and crushes throughput when
    // many flights are being booked concurrently.
    //
    // Using a per-flight semaphore means:
    //   • Hold requests for different flights run in parallel.
    //   • Hold requests for the SAME flight are serialised — which is the
    //     only invariant we actually need to guarantee: no two users can
    //     claim the same seat on the same flight simultaneously.
    //
    // The dictionary itself is never mutated after the semaphore is added
    // for a flight, and ConcurrentDictionary guarantees thread-safe
    // GetOrAdd without a lock on the hot path.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim>
        _flightGates = new();

    private static SemaphoreSlim GateFor(int flightId)
        => _flightGates.GetOrAdd(flightId, _ => new SemaphoreSlim(1, 1));

    public SeatRealtimeService(
        AppDbContext                  db,
        ISeatBroadcaster              broadcaster,
        IBookingRepository            bookingRepository,
        IConfiguration                config,
        ILogger<SeatRealtimeService>  logger)
    {
        _db                = db;
        _broadcaster       = broadcaster;
        _bookingRepository = bookingRepository;
        _logger            = logger;
        _holdMinutes       = config.GetValue<int>("SeatHold:HoldMinutes", 10);
    }

    // ── HoldSeat ─────────────────────────────────────────────────────

    public async Task<HoldResult> HoldSeatAsync(
        int flightId, string cabinClass, string seatCode, string userId, string connectionId,
        CancellationToken ct = default)
    {
        var gate = GateFor(flightId);
        await gate.WaitAsync(ct);
        try
        {
            await ExpireHoldsAsync(flightId, ct);

            if (!TryParseSeatCode(seatCode, out var row, out var letter))
                return new HoldResult(false, $"Invalid seat code format: {seatCode}");

            // Parse the requested cabin class so we only match seats in the
            // correct cabin — prevents Economy 1A from colliding with Business 1A.
            if (!Enum.TryParse<CabinClass>(
                    cabinClass.Replace(" ", ""), ignoreCase: true, out var cc))
                return new HoldResult(false, $"Invalid cabin class: {cabinClass}");

            var seat = await _db.Seats.FirstOrDefaultAsync(
                s => s.FlightId  == flightId
                  && s.CabinClass == cc
                  && s.Row        == row
                  && s.Letter     == letter, ct);

            if (seat is null)
                return new HoldResult(false,
                    $"Seat {seatCode} not found in {cabinClass} on flight {flightId}.");

            if (seat.Status != SeatStatus.Available)
                return new HoldResult(false,
                    $"Seat {seatCode} is not available ({seat.Status}).");

            seat.Status = SeatStatus.Pending;

            _db.SeatHolds.Add(new SeatHold
            {
                FlightId     = flightId,
                SeatId       = seat.Id,
                SeatCode     = seatCode,
                CabinClass   = cabinClass,
                UserId       = userId,
                ConnectionId = connectionId,
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_holdMinutes)
            });

            await _db.SaveChangesAsync(ct);
            await _broadcaster.BroadcastSeatStatusAsync(flightId, cabinClass, seatCode, "pending", ct);
            _logger.LogInformation("Hold: {Code} cabin={Cabin} flight={F} user={U}",
                seatCode, cabinClass, flightId, userId);

            return new HoldResult(true, "Seat held.", seatCode);
        }
        finally { gate.Release(); }
    }

    // ── ReleaseHold ──────────────────────────────────────────────────

    public async Task ReleaseHoldAsync(
        int flightId, string cabinClass, string seatCode, string userId,
        CancellationToken ct = default)
    {
        var gate = GateFor(flightId);
        await gate.WaitAsync(ct);
        try
        {
            var hold = await _db.SeatHolds.FirstOrDefaultAsync(
                h => h.FlightId  == flightId
                  && h.SeatCode   == seatCode
                  && h.UserId     == userId
                  && !h.IsConfirmed, ct);

            if (hold is not null)
                await ReleaseSingleHoldAsync(hold, cabinClass, ct);
        }
        finally { gate.Release(); }
    }

    public async Task ReleaseAllHoldsForConnectionAsync(
        string connectionId, CancellationToken ct = default)
    {
        var holds = await _db.SeatHolds
            .Where(h => h.ConnectionId == connectionId && !h.IsConfirmed)
            .ToListAsync(ct);

        var byFlight = holds.GroupBy(h => h.FlightId);
        foreach (var group in byFlight)
        {
            var gate = GateFor(group.Key);
            await gate.WaitAsync(ct);
            try
            {
                foreach (var hold in group)
                    // CabinClass is stored on the hold — read it directly
                    await ReleaseSingleHoldAsync(hold, hold.CabinClass, ct);
            }
            finally { gate.Release(); }
        }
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
        {
            // Use cabinClass from the booking context; all seats being confirmed
            // belong to the same cabin class (single booking flow).
            var confirmedHold = holds.FirstOrDefault(h => h.SeatCode == code);
            var cabin = confirmedHold?.CabinClass ?? "Economy";
            await _broadcaster.BroadcastSeatStatusAsync(flightId, cabin, code, "reserved", ct);
        }
    }

    // ── ExpireAllHolds (global sweep) ────────────────────────────────

    public async Task ExpireAllHoldsAsync(CancellationToken ct = default)
    {
        // Find all expired holds first (no lock needed for the read — worst
        // case we try to expire a hold that was just confirmed; the status
        // check below handles that gracefully).
        var now = DateTime.UtcNow;
        var expired = await _db.SeatHolds
            .Where(h => !h.IsConfirmed && h.ExpiresAtUtc <= now)
            .ToListAsync(ct);

        if (expired.Count == 0) return;

        // Process expired holds grouped by flight so we only lock each
        // flight gate once, while still allowing multiple flights to be
        // processed concurrently.
        var byFlight = expired.GroupBy(h => h.FlightId);
        foreach (var group in byFlight)
        {
            var gate = GateFor(group.Key);
            // Non-blocking try: skip this flight if it is already being
            // processed by a concurrent HoldSeat/Release call.
            if (!await gate.WaitAsync(0, ct)) continue;
            try
            {
                foreach (var hold in group)
                {
                    var seat = await _db.Seats.FindAsync([hold.SeatId], ct);
                    if (seat?.Status == SeatStatus.Pending)
                        seat.Status = SeatStatus.Available;
                    _db.SeatHolds.Remove(hold);
                }

                await _db.SaveChangesAsync(ct);
            }
            finally { gate.Release(); }

            // Broadcast outside the lock — fine because the DB is already committed.
            foreach (var hold in group)
            {
                await _broadcaster.BroadcastSeatStatusAsync(
                    hold.FlightId, hold.CabinClass, hold.SeatCode, "available", ct);

                _logger.LogInformation(
                    "SeatHold expired: {Code} cabin={Cabin} flight={F} userId={U}",
                    hold.SeatCode, hold.CabinClass, hold.FlightId, hold.UserId);
            }
        }

        _logger.LogInformation(
            "SeatHoldCleanup: expired {Count} hold(s).", expired.Count);

        // ── Also sweep expired CabinPassengerReservations ────────────
        var now2 = DateTime.UtcNow;
        var expiredPaxRes = await _db.CabinPassengerReservations
            .Where(r => !r.IsConfirmed && r.ExpiresAtUtc <= now2)
            .ToListAsync(ct);

        if (expiredPaxRes.Count > 0)
        {
            _db.CabinPassengerReservations.RemoveRange(expiredPaxRes);
            await _db.SaveChangesAsync(ct);

            foreach (var r in expiredPaxRes)
                _logger.LogInformation(
                    "CabinPassengerReservation expired (sweep): flight={F} cabin={C} user={U}",
                    r.FlightId, r.CabinClass, r.UserId);
        }
    }

    public async Task<IEnumerable<SeatStatusDto>> GetSeatMapAsync(
        int flightId, string cabinClass,
        string? currentUserId = null,
        CancellationToken ct = default)
    {
        // Expire stale holds under the flight gate so the expiry doesn't race
        // with a concurrent HoldSeatAsync for the same flight.
        var gate = GateFor(flightId);
        await gate.WaitAsync(ct);
        try
        {
            await ExpireHoldsAsync(flightId, ct);
        }
        finally { gate.Release(); }

        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""), ignoreCase: true, out var cc))
            return [];

        var seats = await _db.Seats
            .Where(s => s.FlightId == flightId && s.CabinClass == cc)
            .OrderBy(s => s.Row).ThenBy(s => s.Letter)
            .ToListAsync(ct);

        // ═══ DIAGNOSTIC: Log seat statuses for occupied seats ═══
        var occupiedSeats = seats.Where(s => s.Status != SeatStatus.Available).ToList();
        if (occupiedSeats.Any())
        {
            _logger.LogWarning(
                "=== GetSeatMapAsync: FlightId={FlightId}, Cabin={Cabin}, Found {Count} non-available seats ===",
                flightId, cabinClass, occupiedSeats.Count);

            foreach (var seat in occupiedSeats)
            {
                // Find associated SeatReservations to understand WHY the seat is occupied
                var reservations = await _db.SeatReservations
                    .Include(sr => sr.Booking)
                    .Where(sr => sr.SeatId == seat.Id && sr.FlightId == flightId)
                    .ToListAsync(ct);

                if (reservations.Any())
                {
                    foreach (var res in reservations)
                    {
                        _logger.LogWarning(
                            "Seat {SeatCode} (ID:{SeatId}) Status={Status} | " +
                            "SeatReservation ID:{ResId} | " +
                            "Booking:{BookingRef} Status:{BookingStatus} | " +
                            "IsConfirmed:{IsConfirmed} IsCheckedIn:{IsCheckedIn}",
                            seat.SeatCode, seat.Id, seat.Status,
                            res.Id,
                            res.Booking?.BookingReference ?? "NULL", res.Booking?.Status.ToString() ?? "NULL",
                            res.IsConfirmed, res.IsCheckedIn);
                    }
                }
                else
                {
                    _logger.LogWarning(
                        "Seat {SeatCode} (ID:{SeatId}) Status={Status} | NO SeatReservation found!",
                        seat.SeatCode, seat.Id, seat.Status);
                }
            }
            _logger.LogWarning("=== End seat status diagnostic ===");
        }
        // ═══ END DIAGNOSTIC ═══

        // Build a set of seat IDs owned by the current user so each
        // SeatStatusDto can carry IsOwnedByCurrentUser without an extra
        // per-seat query.
        HashSet<int> ownedSeatIds = [];
        if (!string.IsNullOrEmpty(currentUserId))
        {
            var seatIds = seats.Select(s => s.Id).ToList();
            ownedSeatIds = (await _db.SeatHolds
                .Where(h => h.FlightId   == flightId
                         && h.UserId     == currentUserId
                         && !h.IsConfirmed
                         && seatIds.Contains(h.SeatId))
                .Select(h => h.SeatId)
                .ToListAsync(ct))
                .ToHashSet();
        }

        // SeatCode is computed — read in-memory after materialisation
        return seats.Select(s => new SeatStatusDto(
            s.Id, s.SeatCode, s.Row, s.Letter,
            s.CabinClass.ToString(), s.SeatType.ToString(),
            StatusLabel(s.Status), s.ExtraPrice,
            ownedSeatIds.Contains(s.Id)));
    }

    public async Task<int> CountAvailableSeatsAsync(
        int flightId, string cabinClass,
        CancellationToken ct = default)
    {
        // Expire stale holds first so counts are accurate
        await ExpireHoldsAsync(flightId, ct);

        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""), ignoreCase: true, out var cc))
            return 0;

        return await _db.Seats
            .CountAsync(s => s.FlightId   == flightId
                          && s.CabinClass == cc
                          && s.Status     == SeatStatus.Available, ct);
    }

    // ── Private helpers ───────────────────────────────────────────────

    private async Task ReleaseSingleHoldAsync(SeatHold hold, string cabinClass, CancellationToken ct)
    {
        var seat = await _db.Seats.FindAsync([hold.SeatId], ct);
        if (seat?.Status == SeatStatus.Pending)
            seat.Status = SeatStatus.Available;

        _db.SeatHolds.Remove(hold);
        await _db.SaveChangesAsync(ct);

        await _broadcaster.BroadcastSeatStatusAsync(
            hold.FlightId, cabinClass, hold.SeatCode, "available", ct);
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
            await _broadcaster.BroadcastSeatStatusAsync(
                flightId, h.CabinClass, h.SeatCode, "available", ct);
        }

        if (expired.Count > 0) await _db.SaveChangesAsync(ct);
    }

    // ── Passenger-count reservation ──────────────────────────────────

    /// <inheritdoc/>
    public async Task<(bool Success, int Remaining)> ReservePassengersAsync(
        int flightId, string cabinClass, string userId, int passengerCount,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""), ignoreCase: true, out var cc))
            return (false, 0);

        // Check if user already has an active booking for this flight
        // UserId is a GUID string, not an int - query via BookingRepository
        var userBookings = await _db.Set<Booking>()
            .Where(b => b.UserId == userId && b.FlightId.HasValue)
            .ToListAsync(ct);

        var activeBookings = userBookings
            .Where(b => b.FlightId.Value == flightId
                     && (b.Status == Domain.Enums.BookingStatus.Pending
                      || b.Status == Domain.Enums.BookingStatus.Confirmed
                      || b.Status == Domain.Enums.BookingStatus.CheckedIn))
            .ToList();

        _logger.LogInformation("[SEAT RESERVATION] Checked active bookings for UserId={UserId}, FlightId={FlightId}, Found={Count}", 
            userId, flightId, activeBookings.Count);

        if (activeBookings.Any())
        {
            foreach (var booking in activeBookings)
            {
                _logger.LogWarning("[SEAT RESERVATION] Active booking found: {BookingRef}, Status={Status}, FlightId={FlightId}",
                    booking.BookingReference, booking.Status, booking.FlightId);
            }
            
            _logger.LogWarning(
                "[SEAT RESERVATION] BLOCKED: User {UserId} already has active booking for flight {FlightId}",
                userId, flightId);
            return (false, 0);
        }
        
        _logger.LogInformation("[SEAT RESERVATION] No active bookings found, proceeding with reservation");

        var gate = GateFor(flightId);
        await gate.WaitAsync(ct);
        try
        {
            // Expire stale reservations first so capacity is accurate
            await ExpirePassengerReservationsAsync(flightId, ct);

            var remaining = await ComputeRemainingCapacityAsync(flightId, cc, userId, ct);

            if (remaining < passengerCount)
                return (false, remaining);

            // Upsert: remove any existing active reservation for this user
            var existing = await _db.CabinPassengerReservations.FirstOrDefaultAsync(
                r => r.FlightId   == flightId
                  && r.CabinClass == cabinClass
                  && r.UserId     == userId
                  && !r.IsConfirmed, ct);

            if (existing is not null)
                _db.CabinPassengerReservations.Remove(existing);

            _db.CabinPassengerReservations.Add(new CabinPassengerReservation
            {
                FlightId       = flightId,
                CabinClass     = cabinClass,
                UserId         = userId,
                PassengerCount = passengerCount,
                CreatedAtUtc   = DateTime.UtcNow,
                ExpiresAtUtc   = DateTime.UtcNow.AddMinutes(_holdMinutes)
            });

            await _db.SaveChangesAsync(ct);

            // Recalculate remaining after inserting (for the response)
            var afterRemaining = await ComputeRemainingCapacityAsync(
                flightId, cc, userId, ct);

            _logger.LogInformation(
                "PassengerReserve: flight={F} cabin={C} user={U} pax={P} remaining={R}",
                flightId, cabinClass, userId, passengerCount, afterRemaining);

            return (true, afterRemaining);
        }
        finally { gate.Release(); }
    }

    /// <inheritdoc/>
    public async Task ReleasePassengerReservationAsync(
        int flightId, string cabinClass, string userId,
        CancellationToken ct = default)
    {
        var gate = GateFor(flightId);
        await gate.WaitAsync(ct);
        try
        {
            var reservation = await _db.CabinPassengerReservations.FirstOrDefaultAsync(
                r => r.FlightId   == flightId
                  && r.CabinClass == cabinClass
                  && r.UserId     == userId
                  && !r.IsConfirmed, ct);

            if (reservation is null) return;

            _db.CabinPassengerReservations.Remove(reservation);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "PassengerRelease: flight={F} cabin={C} user={U} pax={P}",
                flightId, cabinClass, userId, reservation.PassengerCount);
        }
        finally { gate.Release(); }
    }

    /// <inheritdoc/>
    public async Task<int> GetRemainingCabinCapacityAsync(
        int flightId, string cabinClass,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""), ignoreCase: true, out var cc))
            return 0;

        await ExpirePassengerReservationsAsync(flightId, ct);
        // Null userId → count all active reservations (no exclusion)
        return await ComputeRemainingCapacityAsync(flightId, cc, null, ct);
    }

    // ── Capacity helpers ──────────────────────────────────────────────

    /// <summary>
    /// Computes remaining cabin capacity:
    ///   capacity − reservedByOthers − confirmedBooked
    ///
    /// When <paramref name="excludeUserId"/> is non-null the current user's own
    /// active reservation is excluded so they can re-enter without being blocked
    /// by their own previous reservation.
    /// </summary>
    private async Task<int> ComputeRemainingCapacityAsync(
        int flightId, CabinClass cc, string? excludeUserId,
        CancellationToken ct)
    {
        // Total physical seats in this cabin
        int total = await _db.Seats
            .CountAsync(s => s.FlightId == flightId && s.CabinClass == cc, ct);

        if (total == 0) return 0;

        // Sum of active passenger-count reservations (excluding current user's own)
        var reservedQuery = _db.CabinPassengerReservations
            .Where(r => r.FlightId   == flightId
                     && r.CabinClass == cc.ToString()
                     && !r.IsConfirmed);

        if (!string.IsNullOrEmpty(excludeUserId))
            reservedQuery = reservedQuery.Where(r => r.UserId != excludeUserId);

        int reservedPax = reservedQuery.Any()
            ? await reservedQuery.SumAsync(r => r.PassengerCount, ct)
            : 0;

        // Confirmed/occupied seats (payment complete — permanently consumed)
        int confirmedSeats = await _db.Seats
            .CountAsync(s => s.FlightId   == flightId
                          && s.CabinClass == cc
                          && (s.Status == SeatStatus.Reserved || s.Status == SeatStatus.Occupied),
                        ct);

        return Math.Max(0, total - reservedPax - confirmedSeats);
    }

    private async Task ExpirePassengerReservationsAsync(int flightId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var expired = await _db.CabinPassengerReservations
            .Where(r => r.FlightId == flightId && !r.IsConfirmed && r.ExpiresAtUtc <= now)
            .ToListAsync(ct);

        if (expired.Count == 0) return;

        _db.CabinPassengerReservations.RemoveRange(expired);
        await _db.SaveChangesAsync(ct);

        foreach (var r in expired)
            _logger.LogInformation(
                "PassengerReservation expired: flight={F} cabin={C} user={U} pax={P}",
                r.FlightId, r.CabinClass, r.UserId, r.PassengerCount);
    }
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
