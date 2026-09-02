using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Helpers;

namespace Eiphorus.Tests;

public class FlightStatusHelperTests
{
    [Theory]
    [InlineData(10, 59, FlightStatus.Scheduled)]
    [InlineData(11, 0, FlightStatus.Departed)]
    [InlineData(12, 59, FlightStatus.Departed)]
    [InlineData(13, 0, FlightStatus.Completed)]
    public void OneWay_UsesAirportTimezoneAndExactUtcBoundaries(
        int hour,
        int minute,
        FlightStatus expectedStatus)
    {
        var flight = CreateOneWayFlight();
        var nowUtc = new DateTime(2026, 8, 20, hour, minute, 0, DateTimeKind.Utc);

        var status = FlightStatusHelper.ComputeFlightStatus(flight, nowUtc);

        Assert.Equal(expectedStatus, status);
    }

    [Theory]
    [InlineData(2026, 8, 20, 10, 59, FlightStatus.Scheduled)]
    [InlineData(2026, 8, 20, 11, 0, FlightStatus.Departed)]
    [InlineData(2026, 8, 22, 16, 59, FlightStatus.Departed)]
    [InlineData(2026, 8, 22, 17, 0, FlightStatus.Completed)]
    public void RoundTrip_RemainsInProgressUntilReturnArrivalUtc(
        int year,
        int month,
        int day,
        int hour,
        int minute,
        FlightStatus expectedStatus)
    {
        var flight = CreateOneWayFlight();
        flight.TripType = TripType.RoundTrip;
        flight.ReturnFlightDate = new DateOnly(2026, 8, 22);
        flight.ReturnDepartureTime = new TimeOnly(15, 0);
        flight.ReturnDurationMinutes = 180;
        flight.ReturnDepartureAirport = new Airport { TimeZoneId = "Europe/London" };
        flight.ReturnArrivalAirport = new Airport { TimeZoneId = "Asia/Baku" };

        var nowUtc = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);

        var status = FlightStatusHelper.ComputeFlightStatus(flight, nowUtc);

        Assert.Equal(expectedStatus, status);
    }

    private static Flight CreateOneWayFlight() => new()
    {
        FlightDate = new DateOnly(2026, 8, 20),
        DepartureTime = new TimeOnly(15, 0),
        ArrivalTime = new TimeOnly(14, 0),
        DurationMinutes = 120,
        TripType = TripType.OneWay,
        Status = FlightStatus.Scheduled,
        DepartureAirport = new Airport { TimeZoneId = "Asia/Baku" },
        ArrivalAirport = new Airport { TimeZoneId = "Europe/London" }
    };
}
