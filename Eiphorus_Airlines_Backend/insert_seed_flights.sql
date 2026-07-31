USE Eiphorus_Airlines;
GO

SET IDENTITY_INSERT Flights ON;

-- EA101: GYD → IST  (One Way)
INSERT INTO Flights (
    Id, AircraftId, Airline, ArrivalAirportId, ArrivalTime,
    AvailableSeats, CreatedAt, DaysOfWeekJson, DepartureAirportId,
    DepartureTime, DurationMinutes, FlightDate, FlightNumber,
    OperationEndDate, OperationStartDate, PriceBusiness, PriceCurrency,
    PriceEconomy, RouteFrom, RouteTo, Status, Stops, TotalSeats, TripType,
    ReturnFlightDate, ReturnDepartureTime, ReturnArrivalTime,
    ReturnDurationMinutes, ReturnDepartureAirportId, ReturnArrivalAirportId
) VALUES (
    1, 1, 'Eiphorus Airlines', 2, '11:30',
    0, '2026-07-30T00:00:01', '', 1,
    '09:00', 210, '2026-08-20', 'EA101',
    '0001-01-01', '0001-01-01', 350.00, 'USD',
    120.00, 'GYD', 'IST', 0, 0, 0, 0,
    NULL, NULL, NULL, NULL, NULL, NULL
);

-- EA102: GYD ↔ IST  (Round Trip — return leg embedded)
INSERT INTO Flights (
    Id, AircraftId, Airline, ArrivalAirportId, ArrivalTime,
    AvailableSeats, CreatedAt, DaysOfWeekJson, DepartureAirportId,
    DepartureTime, DurationMinutes, FlightDate, FlightNumber,
    OperationEndDate, OperationStartDate, PriceBusiness, PriceCurrency,
    PriceEconomy, RouteFrom, RouteTo, Status, Stops, TotalSeats, TripType,
    ReturnFlightDate, ReturnDepartureTime, ReturnArrivalTime,
    ReturnDurationMinutes, ReturnDepartureAirportId, ReturnArrivalAirportId
) VALUES (
    2, 1, 'Eiphorus Airlines', 2, '11:30',
    0, '2026-07-30T00:00:01', '', 1,
    '09:00', 210, '2026-08-20', 'EA102',
    '0001-01-01', '0001-01-01', 370.00, 'USD',
    130.00, 'GYD', 'IST', 0, 0, 0, 1,
    '2026-08-27', '13:00', '16:30', 150, 2, 1
);

-- EA201: DXB ↔ LHR  (Round Trip — return leg embedded)
INSERT INTO Flights (
    Id, AircraftId, Airline, ArrivalAirportId, ArrivalTime,
    AvailableSeats, CreatedAt, DaysOfWeekJson, DepartureAirportId,
    DepartureTime, DurationMinutes, FlightDate, FlightNumber,
    OperationEndDate, OperationStartDate, PriceBusiness, PriceCurrency,
    PriceEconomy, PriceFirst, RouteFrom, RouteTo, Status, Stops, TotalSeats, TripType,
    ReturnFlightDate, ReturnDepartureTime, ReturnArrivalTime,
    ReturnDurationMinutes, ReturnDepartureAirportId, ReturnArrivalAirportId
) VALUES (
    3, 5, 'Eiphorus Airlines', 10, '13:15',
    0, '2026-07-30T00:00:01', '', 4,
    '08:30', 465, '2026-08-25', 'EA201',
    '0001-01-01', '0001-01-01', 1200.00, 'USD',
    450.00, 2500.00, 'DXB', 'LHR', 0, 0, 0, 1,
    '2026-09-01', '10:00', '20:45', 465, 10, 4
);

-- EA301: DXB → AUH  (One Way)
INSERT INTO Flights (
    Id, AircraftId, Airline, ArrivalAirportId, ArrivalTime,
    AvailableSeats, CreatedAt, DaysOfWeekJson, DepartureAirportId,
    DepartureTime, DurationMinutes, FlightDate, FlightNumber,
    OperationEndDate, OperationStartDate, PriceBusiness, PriceCurrency,
    PriceEconomy, RouteFrom, RouteTo, Status, Stops, TotalSeats, TripType,
    ReturnFlightDate, ReturnDepartureTime, ReturnArrivalTime,
    ReturnDurationMinutes, ReturnDepartureAirportId, ReturnArrivalAirportId
) VALUES (
    4, 13, 'Eiphorus Airlines', 5, '11:10',
    0, '2026-07-30T00:00:01', '', 4,
    '10:00', 70, '2026-08-28', 'EA301',
    '0001-01-01', '0001-01-01', 150.00, 'USD',
    80.00, 'DXB', 'AUH', 0, 0, 0, 0,
    NULL, NULL, NULL, NULL, NULL, NULL
);

-- EA401: IST → JFK  (One Way)
INSERT INTO Flights (
    Id, AircraftId, Airline, ArrivalAirportId, ArrivalTime,
    AvailableSeats, CreatedAt, DaysOfWeekJson, DepartureAirportId,
    DepartureTime, DurationMinutes, FlightDate, FlightNumber,
    OperationEndDate, OperationStartDate, PriceBusiness, PriceCurrency,
    PriceEconomy, PriceFirst, RouteFrom, RouteTo, Status, Stops, TotalSeats, TripType,
    ReturnFlightDate, ReturnDepartureTime, ReturnArrivalTime,
    ReturnDurationMinutes, ReturnDepartureAirportId, ReturnArrivalAirportId
) VALUES (
    5, 7, 'Eiphorus Airlines', 15, '13:20',
    0, '2026-07-30T00:00:01', '', 2,
    '09:30', 650, '2026-09-05', 'EA401',
    '0001-01-01', '0001-01-01', 1800.00, 'USD',
    600.00, 3500.00, 'IST', 'JFK', 0, 0, 0, 0,
    NULL, NULL, NULL, NULL, NULL, NULL
);

-- EA501: LHR → FRA  (One Way)
INSERT INTO Flights (
    Id, AircraftId, Airline, ArrivalAirportId, ArrivalTime,
    AvailableSeats, CreatedAt, DaysOfWeekJson, DepartureAirportId,
    DepartureTime, DurationMinutes, FlightDate, FlightNumber,
    OperationEndDate, OperationStartDate, PriceBusiness, PriceCurrency,
    PriceEconomy, RouteFrom, RouteTo, Status, Stops, TotalSeats, TripType,
    ReturnFlightDate, ReturnDepartureTime, ReturnArrivalTime,
    ReturnDurationMinutes, ReturnDepartureAirportId, ReturnArrivalAirportId
) VALUES (
    6, 2, 'Eiphorus Airlines', 7, '12:15',
    0, '2026-07-30T00:00:01', '', 10,
    '09:45', 90, '2026-09-10', 'EA501',
    '0001-01-01', '0001-01-01', 280.00, 'USD',
    110.00, 'LHR', 'FRA', 0, 0, 0, 0,
    NULL, NULL, NULL, NULL, NULL, NULL
);

SET IDENTITY_INSERT Flights OFF;

-- Register migration in EF history (skip if already present)
IF NOT EXISTS (
    SELECT 1 FROM __EFMigrationsHistory
    WHERE MigrationId = '20260730000001_AddReturnLegToFlight'
)
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20260730000001_AddReturnLegToFlight', '8.0.11');
END
GO

PRINT 'All 6 seed flights inserted. Migration registered.';
GO
