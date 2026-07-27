using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Eiphorus_Airlines.Hubs;

/// <summary>
/// SignalR hub for real-time seat map updates.
///
/// Client groups: "flight-{flightId}"
///   - Join via JoinFlight(flightId)
///   - Leave via LeaveFlight(flightId) or auto on disconnect
///
/// Server → Client messages:
///   SeatStatusChanged: { flightId, seatCode, status }
///
/// Client → Server calls:
///   JoinFlight(flightId)
///   LeaveFlight(flightId)
///   HoldSeat(flightId, seatCode)
///   ReleaseSeat(flightId, seatCode)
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

    public async Task JoinFlight(int flightId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"flight-{flightId}");
    }

    public async Task LeaveFlight(int flightId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"flight-{flightId}");
    }

    // ── Seat actions ──────────────────────────────────────────────────

    public async Task HoldSeat(int flightId, string seatCode)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            await Clients.Caller.SendAsync("Error", "Not authenticated.");
            return;
        }

        var result = await _seatService.HoldSeatAsync(
            flightId, seatCode, userId, Context.ConnectionId);

        if (!result.Success)
            await Clients.Caller.SendAsync("HoldFailed", new { seatCode, reason = result.Message });
    }

    public async Task ReleaseSeat(int flightId, string seatCode)
    {
        var userId = GetUserId();
        if (userId is null) return;

        await _seatService.ReleaseHoldAsync(flightId, seatCode, userId);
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
        //     A background job can also sweep them periodically.
        //   - If the user genuinely abandons the page, the hold expires after
        //     SeatHold:HoldMinutes (default 10 min) and becomes available again.
        //
        // If you want more aggressive cleanup, add a background hosted service
        // that periodically calls ISeatRealtimeService.ExpireHoldsAsync() for
        // all flights, rather than hooking into disconnect events.
        await base.OnDisconnectedAsync(exception);
    }

    // ── Helpers ───────────────────────────────────────────────────────

    private string? GetUserId()
        => Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
}
