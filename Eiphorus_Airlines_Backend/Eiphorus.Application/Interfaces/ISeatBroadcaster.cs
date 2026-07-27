namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Abstracts SignalR broadcasting so the Infrastructure/Application layers
/// do not depend on the API project's SeatHub type.
/// The implementation in the API project (SignalRSeatBroadcaster) resolves
/// IHubContext&lt;SeatHub&gt; and delegates to it.
/// </summary>
public interface ISeatBroadcaster
{
    /// <summary>
    /// Push a seat status change to all SignalR clients watching the flight.
    /// </summary>
    Task BroadcastSeatStatusAsync(
        int    flightId,
        string seatCode,
        string status,      // "available" | "pending" | "reserved" | "occupied"
        CancellationToken ct = default);
}
