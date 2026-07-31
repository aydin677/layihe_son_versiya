using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnLegToFlight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── 1. Add nullable return-leg columns to Flights ────────────
            migrationBuilder.AddColumn<DateOnly>(
                name: "ReturnFlightDate",
                table: "Flights",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ReturnDepartureTime",
                table: "Flights",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ReturnArrivalTime",
                table: "Flights",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnDurationMinutes",
                table: "Flights",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnDepartureAirportId",
                table: "Flights",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnArrivalAirportId",
                table: "Flights",
                type: "int",
                nullable: true);

            // ── 2. FK indexes for the new airport references ─────────────
            migrationBuilder.CreateIndex(
                name: "IX_Flights_ReturnDepartureAirportId",
                table: "Flights",
                column: "ReturnDepartureAirportId");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_ReturnArrivalAirportId",
                table: "Flights",
                column: "ReturnArrivalAirportId");

            // ── 3. FK constraints (NO ACTION — avoid multiple cascade paths)
            migrationBuilder.AddForeignKey(
                name: "FK_Flights_Airports_ReturnDepartureAirportId",
                table: "Flights",
                column: "ReturnDepartureAirportId",
                principalTable: "Airports",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Flights_Airports_ReturnArrivalAirportId",
                table: "Flights",
                column: "ReturnArrivalAirportId",
                principalTable: "Airports",
                principalColumn: "Id");

            // ── 4. Remove old 8 seed rows (EA102R and EA201R included) ───
            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValues: new object[] { 1, 2, 3, 4, 5, 6, 7, 8 });

            // ── 5. Insert new 6 seed rows ────────────────────────────────

            // EA101: GYD → IST  (One Way)
            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] {
                    "Id","AircraftId","Airline","ArrivalAirportId","ArrivalTime",
                    "AvailableSeats","CreatedAt","DaysOfWeekJson","DepartureAirportId",
                    "DepartureTime","DurationMinutes","FlightDate","FlightNumber",
                    "OperationEndDate","OperationStartDate","PriceBusiness","PriceCurrency",
                    "PriceEconomy","RouteFrom","RouteTo","Status","Stops","TotalSeats","TripType",
                    "ReturnFlightDate","ReturnDepartureTime","ReturnArrivalTime",
                    "ReturnDurationMinutes","ReturnDepartureAirportId","ReturnArrivalAirportId"
                },
                values: new object[] {
                    1, 1, "Eiphorus Airlines", 2, new TimeOnly(11, 30),
                    0, new DateTime(2026,7,30,0,0,1,DateTimeKind.Utc), "", 1,
                    new TimeOnly(9, 0), 210, new DateOnly(2026,8,20), "EA101",
                    new DateOnly(1,1,1), new DateOnly(1,1,1), 350m, "USD",
                    120m, "GYD", "IST", 0, 0, 0, 0,
                    null, null, null, null, null, null
                });

            // EA102: GYD ↔ IST  (Round Trip — return leg embedded)
            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] {
                    "Id","AircraftId","Airline","ArrivalAirportId","ArrivalTime",
                    "AvailableSeats","CreatedAt","DaysOfWeekJson","DepartureAirportId",
                    "DepartureTime","DurationMinutes","FlightDate","FlightNumber",
                    "OperationEndDate","OperationStartDate","PriceBusiness","PriceCurrency",
                    "PriceEconomy","RouteFrom","RouteTo","Status","Stops","TotalSeats","TripType",
                    "ReturnFlightDate","ReturnDepartureTime","ReturnArrivalTime",
                    "ReturnDurationMinutes","ReturnDepartureAirportId","ReturnArrivalAirportId"
                },
                values: new object[] {
                    2, 1, "Eiphorus Airlines", 2, new TimeOnly(11, 30),
                    0, new DateTime(2026,7,30,0,0,1,DateTimeKind.Utc), "", 1,
                    new TimeOnly(9, 0), 210, new DateOnly(2026,8,20), "EA102",
                    new DateOnly(1,1,1), new DateOnly(1,1,1), 370m, "USD",
                    130m, "GYD", "IST", 0, 0, 0, 1,
                    // Return: IST(id=2) 13:00 → GYD(id=1) 16:30  on 2026-08-27  150 min
                    new DateOnly(2026,8,27), new TimeOnly(13,0), new TimeOnly(16,30),
                    150, 2, 1
                });

            // EA201: DXB ↔ LHR  (Round Trip — return leg embedded)
            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] {
                    "Id","AircraftId","Airline","ArrivalAirportId","ArrivalTime",
                    "AvailableSeats","CreatedAt","DaysOfWeekJson","DepartureAirportId",
                    "DepartureTime","DurationMinutes","FlightDate","FlightNumber",
                    "OperationEndDate","OperationStartDate","PriceBusiness","PriceCurrency",
                    "PriceEconomy","PriceFirst","RouteFrom","RouteTo","Status","Stops","TotalSeats","TripType",
                    "ReturnFlightDate","ReturnDepartureTime","ReturnArrivalTime",
                    "ReturnDurationMinutes","ReturnDepartureAirportId","ReturnArrivalAirportId"
                },
                values: new object[] {
                    3, 5, "Eiphorus Airlines", 10, new TimeOnly(13, 15),
                    0, new DateTime(2026,7,30,0,0,1,DateTimeKind.Utc), "", 4,
                    new TimeOnly(8, 30), 465, new DateOnly(2026,8,25), "EA201",
                    new DateOnly(1,1,1), new DateOnly(1,1,1), 1200m, "USD",
                    450m, 2500m, "DXB", "LHR", 0, 0, 0, 1,
                    // Return: LHR(id=10) 10:00 → DXB(id=4) 20:45  on 2026-09-01  465 min
                    new DateOnly(2026,9,1), new TimeOnly(10,0), new TimeOnly(20,45),
                    465, 10, 4
                });

            // EA301: DXB → AUH  (One Way)
            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] {
                    "Id","AircraftId","Airline","ArrivalAirportId","ArrivalTime",
                    "AvailableSeats","CreatedAt","DaysOfWeekJson","DepartureAirportId",
                    "DepartureTime","DurationMinutes","FlightDate","FlightNumber",
                    "OperationEndDate","OperationStartDate","PriceBusiness","PriceCurrency",
                    "PriceEconomy","RouteFrom","RouteTo","Status","Stops","TotalSeats","TripType",
                    "ReturnFlightDate","ReturnDepartureTime","ReturnArrivalTime",
                    "ReturnDurationMinutes","ReturnDepartureAirportId","ReturnArrivalAirportId"
                },
                values: new object[] {
                    4, 13, "Eiphorus Airlines", 5, new TimeOnly(11, 10),
                    0, new DateTime(2026,7,30,0,0,1,DateTimeKind.Utc), "", 4,
                    new TimeOnly(10, 0), 70, new DateOnly(2026,8,28), "EA301",
                    new DateOnly(1,1,1), new DateOnly(1,1,1), 150m, "USD",
                    80m, "DXB", "AUH", 0, 0, 0, 0,
                    null, null, null, null, null, null
                });

            // EA401: IST → JFK  (One Way)
            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] {
                    "Id","AircraftId","Airline","ArrivalAirportId","ArrivalTime",
                    "AvailableSeats","CreatedAt","DaysOfWeekJson","DepartureAirportId",
                    "DepartureTime","DurationMinutes","FlightDate","FlightNumber",
                    "OperationEndDate","OperationStartDate","PriceBusiness","PriceCurrency",
                    "PriceEconomy","PriceFirst","RouteFrom","RouteTo","Status","Stops","TotalSeats","TripType",
                    "ReturnFlightDate","ReturnDepartureTime","ReturnArrivalTime",
                    "ReturnDurationMinutes","ReturnDepartureAirportId","ReturnArrivalAirportId"
                },
                values: new object[] {
                    5, 7, "Eiphorus Airlines", 15, new TimeOnly(13, 20),
                    0, new DateTime(2026,7,30,0,0,1,DateTimeKind.Utc), "", 2,
                    new TimeOnly(9, 30), 650, new DateOnly(2026,9,5), "EA401",
                    new DateOnly(1,1,1), new DateOnly(1,1,1), 1800m, "USD",
                    600m, 3500m, "IST", "JFK", 0, 0, 0, 0,
                    null, null, null, null, null, null
                });

            // EA501: LHR → FRA  (One Way)
            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] {
                    "Id","AircraftId","Airline","ArrivalAirportId","ArrivalTime",
                    "AvailableSeats","CreatedAt","DaysOfWeekJson","DepartureAirportId",
                    "DepartureTime","DurationMinutes","FlightDate","FlightNumber",
                    "OperationEndDate","OperationStartDate","PriceBusiness","PriceCurrency",
                    "PriceEconomy","RouteFrom","RouteTo","Status","Stops","TotalSeats","TripType",
                    "ReturnFlightDate","ReturnDepartureTime","ReturnArrivalTime",
                    "ReturnDurationMinutes","ReturnDepartureAirportId","ReturnArrivalAirportId"
                },
                values: new object[] {
                    6, 2, "Eiphorus Airlines", 7, new TimeOnly(12, 15),
                    0, new DateTime(2026,7,30,0,0,1,DateTimeKind.Utc), "", 10,
                    new TimeOnly(9, 45), 90, new DateOnly(2026,9,10), "EA501",
                    new DateOnly(1,1,1), new DateOnly(1,1,1), 280m, "USD",
                    110m, "LHR", "FRA", 0, 0, 0, 0,
                    null, null, null, null, null, null
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove FK constraints and indexes added in Up
            migrationBuilder.DropForeignKey(
                name: "FK_Flights_Airports_ReturnDepartureAirportId",
                table: "Flights");

            migrationBuilder.DropForeignKey(
                name: "FK_Flights_Airports_ReturnArrivalAirportId",
                table: "Flights");

            migrationBuilder.DropIndex(
                name: "IX_Flights_ReturnDepartureAirportId",
                table: "Flights");

            migrationBuilder.DropIndex(
                name: "IX_Flights_ReturnArrivalAirportId",
                table: "Flights");

            migrationBuilder.DropColumn(name: "ReturnFlightDate",        table: "Flights");
            migrationBuilder.DropColumn(name: "ReturnDepartureTime",     table: "Flights");
            migrationBuilder.DropColumn(name: "ReturnArrivalTime",       table: "Flights");
            migrationBuilder.DropColumn(name: "ReturnDurationMinutes",   table: "Flights");
            migrationBuilder.DropColumn(name: "ReturnDepartureAirportId", table: "Flights");
            migrationBuilder.DropColumn(name: "ReturnArrivalAirportId",  table: "Flights");
        }
    }
}
