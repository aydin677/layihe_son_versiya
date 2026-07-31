using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Eiphorus_Airlines.Hubs;

/// <summary>
/// SignalR hub for real-time seat map updates.
///
/// Client groups: "flight-{flightId}-{cabinClass}"  (e.g. "flight-3-economy")
///   - Join via JoinFlight(flightId, cabinClass)
///   - Leave via LeaveFlight(flightId, cabinClass) or auto on disconnect
///
/// Server → Client messages:
///   SeatStatusChanged: { flightId, cabinClass, seatCode, status }
///
/// Client → Server calls:
///   JoinFlight(flightId, cabinClass)
///   LeaveFlight(flightId, cabinClass)
///   HoldSeat(flightId, cabinClass, seatCode)
///   ReleaseSeat(flightId, cabinClass, seatCode)
///
/// Cabin isolation: Economy and Business users on the same flight are in
/// separate SignalR groups and never receive each other's seat events.
/// </summary>
[Authorize]
public class SeatHub : Hub
{
    private readonly ISeatRealtimeService _seatService;

    public SeatHub(ISeatRealtimeService seatService)
    {
        _seatService = seatService;
    }

    // ── Group management ──────────────────────────────────────────────

    /// <summary>Join the cabin-scoped seat map group for a flight.</summary>
    public async Task JoinFlight(int flightId, string cabinClass)
    {
        var group = GroupName(flightId, cabinClass);
        await Groups.AddToGroupAsync(Context.ConnectionId, group);
    }

    /// <summary>Leave the cabin-scoped seat map group for a flight.</summary>
    public async Task LeaveFlight(int flightId, string cabinClass)
    {
        var group = GroupName(flightId, cabinClass);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, group);
    }

    // ── Seat actions ──────────────────────────────────────────────────

    public async Task HoldSeat(int flightId, string cabinClass, string seatCode)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            await Clients.Caller.SendAsync("Error", "Not authenticated.");
            return;
        }

        var result = await _seatService.HoldSeatAsync(
            flightId, cabinClass, seatCode, userId, Context.ConnectionId);

        if (!result.Success)
            await Clients.Caller.SendAsync("HoldFailed",
                new { seatCode, cabinClass, reason = result.Message });
    }

    public async Task ReleaseSeat(int flightId, string cabinClass, string seatCode)
    {
        var userId = GetUserId();
        if (userId is null) return;

        await _seatService.ReleaseHoldAsync(flightId, cabinClass, seatCode, userId);
    }

    // ── Lifecycle ─────────────────────────────────────────────────────

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // NOTE: We intentionally do NOT release holds on disconnect.
        //
        // Rationale:
        //   - Bfcache navigation (Back/Forward) closes the WebSocket but the
        //     user returns within seconds. Releasing their hold on disconnect
        //     would broadcast "available" to other users, then re-hold when
        //     the user reconnects — causing flickering and incorrect state.
        //   - Holds have an ExpiresAtUtc field. SeatRealtimeService expires
        //     them lazily on the next hold/map request for the same flight.
        //     A background job also sweeps them periodically.
        //   - If the user genuinely abandons the page, the hold expires after
        //     SeatHold:HoldMinutes (default 15 min) and becomes available again.
        await base.OnDisconnectedAsync(exception);
    }

    // ── Helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Canonical SignalR group name: "flight-{id}-{cabin.toLower()}".
    /// Must match the group name used in SignalRSeatBroadcaster.
    /// </summary>
    private static string GroupName(int flightId, string cabinClass)
        => $"flight-{flightId}-{cabinClass.ToLowerInvariant()}";

    private string? GetUserId()
        => Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
}
