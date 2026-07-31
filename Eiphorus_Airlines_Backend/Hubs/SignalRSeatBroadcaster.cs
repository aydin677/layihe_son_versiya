using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Eiphorus_Airlines.Hubs;

/// <summary>
/// Bridges ISeatBroadcaster (Application/Infrastructure) → IHubContext&lt;SeatHub&gt; (API).
/// Registered as a scoped service in Program.cs so it can be injected anywhere.
/// </summary>
public sealed class SignalRSeatBroadcaster : ISeatBroadcaster
{
    private readonly IHubContext<SeatHub> _hub;

    public SignalRSeatBroadcaster(IHubContext<SeatHub> hub)
    {
        _hub = hub;
    }

    public Task BroadcastSeatStatusAsync(
        int flightId, string cabinClass, string seatCode, string status,
        CancellationToken ct = default)
        => _hub.Clients
               .Group($"flight-{flightId}-{cabinClass.ToLowerInvariant()}")
               .SendAsync("SeatStatusChanged",
                   new { flightId, cabinClass, seatCode, status }, ct);
}
