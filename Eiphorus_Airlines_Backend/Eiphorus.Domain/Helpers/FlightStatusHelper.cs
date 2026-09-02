using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Helpers;

/// <summary>
/// Computes the effective flight status from airport-local schedule data as UTC instants.
/// </summary>
public static class FlightStatusHelper
{
    /// <summary>
    /// Converts the outbound airport-local departure wall time into its UTC instant.
    /// </summary>
    public static DateTime GetOutboundDepartureUtc(Flight flight) =>
        ConvertLocalToUtc(flight.FlightDate, flight.DepartureTime, flight.DepartureAirport?.TimeZoneId,
            "outbound departure");

    /// <summary>
    /// Computes the actual flight status for the complete journey.
    /// </summary>
    /// <param name="flight">The flight entity with its airport navigation properties loaded.</param>
    /// <param name="currentUtc">Current UTC instant; an unspecified value is treated as UTC.</param>
    public static FlightStatus ComputeFlightStatus(Flight flight, DateTime? currentUtc = null)
    {
        ArgumentNullException.ThrowIfNull(flight);

        if (flight.Status == FlightStatus.Cancelled)
            return FlightStatus.Cancelled;

        var nowUtc = NormalizeUtc(currentUtc ?? DateTime.UtcNow);
        var outboundDepartureUtc = GetOutboundDepartureUtc(flight);

        if (nowUtc < outboundDepartureUtc)
            return FlightStatus.Scheduled;

        var journeyArrivalUtc = flight.TripType == TripType.RoundTrip
            ? GetReturnArrivalUtc(flight)
            : outboundDepartureUtc.AddMinutes(flight.DurationMinutes);

        return nowUtc < journeyArrivalUtc
            ? FlightStatus.Departed
            : FlightStatus.Completed;
    }

    /// <summary>
    /// Updates the persisted status from the computed effective status.
    /// </summary>
    public static void UpdateFlightStatus(Flight flight, DateTime? currentUtc = null) =>
        flight.Status = ComputeFlightStatus(flight, currentUtc);

    private static DateTime GetReturnArrivalUtc(Flight flight)
    {
        if (!flight.ReturnFlightDate.HasValue ||
            !flight.ReturnDepartureTime.HasValue ||
            !flight.ReturnDurationMinutes.HasValue)
        {
            throw new InvalidOperationException(
                "Round-trip flights require a return date, departure time, and duration to calculate status.");
        }

        var returnDepartureUtc = ConvertLocalToUtc(
            flight.ReturnFlightDate.Value,
            flight.ReturnDepartureTime.Value,
            flight.ReturnDepartureAirport?.TimeZoneId,
            "return departure");

        return returnDepartureUtc.AddMinutes(flight.ReturnDurationMinutes.Value);
    }

    private static DateTime ConvertLocalToUtc(
        DateOnly date,
        TimeOnly time,
        string? timeZoneId,
        string schedulePart)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            throw new InvalidOperationException($"The {schedulePart} airport timezone is required to calculate flight status.");

        var localWallTime = date.ToDateTime(time, DateTimeKind.Unspecified);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        return TimeZoneInfo.ConvertTimeToUtc(localWallTime, timeZone);
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
