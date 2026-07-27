using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyFlightSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "Stops", "TripType" },
                values: new object[] { new TimeOnly(11, 30, 0), new DateTime(2026, 7, 25, 18, 24, 56, 314, DateTimeKind.Utc).AddTicks(6975), "", new TimeOnly(9, 0, 0), 150, new DateOnly(2026, 8, 20), "EA101", new DateOnly(1, 1, 1), new DateOnly(1, 1, 1), 350m, 120m, 0, 0 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo" },
                values: new object[] { 5, 10, new TimeOnly(7, 0, 0), new DateTime(2026, 7, 25, 18, 24, 56, 314, DateTimeKind.Utc).AddTicks(7119), "", 4, new TimeOnly(2, 30, 0), 450, new DateOnly(2026, 8, 25), "EA201", new DateOnly(1, 1, 1), new DateOnly(1, 1, 1), 1200m, 450m, 2500m, "DXB", "LHR" });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo", "Stops" },
                values: new object[] { 5, 4, new TimeOnly(23, 30, 0), new DateTime(2026, 7, 25, 18, 24, 56, 314, DateTimeKind.Utc).AddTicks(7130), "", 10, new TimeOnly(14, 0, 0), 450, new DateOnly(2026, 9, 1), "EA201R", new DateOnly(1, 1, 1), new DateOnly(1, 1, 1), 1200m, 450m, 2500m, "LHR", "DXB", 0 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PricePremiumEconomy", "RouteFrom", "RouteTo", "Stops", "TripType" },
                values: new object[] { 13, 5, new TimeOnly(10, 50, 0), new DateTime(2026, 7, 25, 18, 24, 56, 314, DateTimeKind.Utc).AddTicks(7140), "", 4, new TimeOnly(10, 0, 0), 50, new DateOnly(2026, 8, 28), "EA301", new DateOnly(1, 1, 1), new DateOnly(1, 1, 1), 150m, 80m, null, "DXB", "AUH", 0, 0 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo", "TripType" },
                values: new object[] { 7, 15, new TimeOnly(15, 30, 0), new DateTime(2026, 7, 25, 18, 24, 56, 314, DateTimeKind.Utc).AddTicks(7149), "", 2, new TimeOnly(11, 30, 0), 660, new DateOnly(2026, 9, 5), "EA401", new DateOnly(1, 1, 1), new DateOnly(1, 1, 1), 1800m, 600m, 3500m, "IST", "JFK", 0 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo", "Stops", "TripType" },
                values: new object[] { 2, 7, new TimeOnly(10, 45, 0), new DateTime(2026, 7, 25, 18, 24, 56, 314, DateTimeKind.Utc).AddTicks(7157), "", 10, new TimeOnly(8, 15, 0), 90, new DateOnly(2026, 9, 10), "EA501", new DateOnly(1, 1, 1), new DateOnly(1, 1, 1), 280m, 110m, null, "LHR", "FRA", 0, 0 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "Stops", "TripType" },
                values: new object[] { new TimeOnly(9, 55, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4759), "[1,2,3,4,5,6,7]", new TimeOnly(7, 30, 0), 145, new DateOnly(2026, 7, 25), "EA201", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, 179m, 1, 1 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo" },
                values: new object[] { 2, 2, new TimeOnly(15, 45, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4950), "[1,2,3,4,5,6,7]", 1, new TimeOnly(13, 20, 0), 155, new DateOnly(2026, 8, 15), "EA203", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, 199m, null, "GYD", "IST" });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo", "Stops" },
                values: new object[] { 4, 2, new TimeOnly(22, 40, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4969), "[1,2,3,4,5,6,7]", 1, new TimeOnly(20, 15, 0), 165, new DateOnly(2026, 9, 10), "EA205", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, 219m, null, "GYD", "IST", 2 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PricePremiumEconomy", "RouteFrom", "RouteTo", "Stops", "TripType" },
                values: new object[] { 2, 3, new TimeOnly(12, 35, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4986), "[1,2,3,4,5,6,7]", 1, new TimeOnly(10, 10, 0), 175, new DateOnly(2026, 7, 26), "EA221", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, null, 269m, "GYD", "SAW", 1, 1 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo", "TripType" },
                values: new object[] { 3, 3, new TimeOnly(18, 5, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5002), "[1,2,3,4,5,6,7]", 1, new TimeOnly(15, 40, 0), 180, new DateOnly(2026, 8, 20), "EA223", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, null, 749m, "GYD", "SAW", 1 });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "AircraftId", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceEconomy", "PriceFirst", "RouteFrom", "RouteTo", "Stops", "TripType" },
                values: new object[] { 5, 3, new TimeOnly(23, 45, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5036), "[1,2,3,4,5,6,7]", 1, new TimeOnly(21, 20, 0), 190, new DateOnly(2026, 9, 5), "EA225", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, null, 899m, "GYD", "SAW", 2, 1 });

            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] { "Id", "AircraftId", "Airline", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "FlightScheduleId", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceCurrency", "PriceEconomy", "PriceFirst", "PricePremiumEconomy", "RouteFrom", "RouteTo", "Status", "Stops", "TripType", "UpdatedAt" },
                values: new object[,]
                {
                    { 7, 3, "Eiphorus Airlines", 4, new TimeOnly(11, 45, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5050), "[1,2,3,4,5,6,7]", 1, new TimeOnly(8, 30, 0), 200, new DateOnly(2026, 7, 28), "EA301", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 349m, "GYD", "DXB", 0, 1, 1, null },
                    { 8, 2, "Eiphorus Airlines", 4, new TimeOnly(16, 25, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5064), "[1,2,3,4,5,6,7]", 1, new TimeOnly(13, 10, 0), 210, new DateOnly(2026, 8, 10), "EA303", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 389m, "GYD", "DXB", 0, 0, 1, null },
                    { 9, 3, "Eiphorus Airlines", 4, new TimeOnly(20, 15, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5078), "[1,2,3,4,5,6,7]", 1, new TimeOnly(17, 0, 0), 220, new DateOnly(2026, 9, 1), "EA305", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 559m, "USD", null, null, null, "GYD", "DXB", 0, 2, 1, null },
                    { 10, 5, "Eiphorus Airlines", 4, new TimeOnly(23, 55, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5092), "[1,2,3,4,5,6,7]", 1, new TimeOnly(20, 40, 0), 230, new DateOnly(2026, 10, 5), "EA307", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 999m, null, "GYD", "DXB", 0, 1, 1, null },
                    { 11, 5, "Eiphorus Airlines", 4, new TimeOnly(2, 35, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5106), "[1,2,3,4,5,6,7]", 1, new TimeOnly(23, 20, 0), 240, new DateOnly(2026, 11, 15), "EA309", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 1149m, null, "GYD", "DXB", 0, 0, 1, null },
                    { 12, 2, "Eiphorus Airlines", 5, new TimeOnly(20, 40, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5121), "[1,2,3,4,5,6,7]", 1, new TimeOnly(18, 30, 0), 250, new DateOnly(2026, 8, 5), "EA410", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 369m, "USD", null, null, null, "GYD", "AUH", 0, 2, 1, null },
                    { 13, 3, "Eiphorus Airlines", 4, new TimeOnly(2, 35, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5287), "[1,2,3,4,5,6,7]", 1, new TimeOnly(23, 20, 0), 260, new DateOnly(2026, 10, 15), "EA308", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 1129m, null, "GYD", "DXB", 0, 1, 0, null },
                    { 14, 3, "Eiphorus Airlines", 3, new TimeOnly(11, 45, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5302), "[1,2,3,4,5,6,7]", 1, new TimeOnly(9, 20, 0), 270, new DateOnly(2026, 11, 1), "EA227", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 789m, null, "GYD", "SAW", 0, 0, 0, null },
                    { 15, 1, "Eiphorus Airlines", 5, new TimeOnly(8, 45, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5135), "[1,2,3,4,5,6,7]", 4, new TimeOnly(8, 0, 0), 45, new DateOnly(2026, 7, 25), "EA501", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 89m, null, null, "DXB", "AUH", 0, 0, 1, null },
                    { 16, 13, "Eiphorus Airlines", 5, new TimeOnly(13, 15, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5149), "[1,2,3,4,5,6,7]", 4, new TimeOnly(12, 30, 0), 45, new DateOnly(2026, 7, 25), "EA503", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 95m, null, null, "DXB", "AUH", 0, 0, 1, null },
                    { 17, 2, "Eiphorus Airlines", 5, new TimeOnly(17, 45, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5163), "[1,2,3,4,5,6,7]", 4, new TimeOnly(17, 0, 0), 45, new DateOnly(2026, 7, 25), "EA505", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 189m, "USD", 99m, null, null, "DXB", "AUH", 0, 0, 1, null },
                    { 18, 1, "Eiphorus Airlines", 5, new TimeOnly(21, 0, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5177), "[1,2,3,4,5,6,7]", 4, new TimeOnly(20, 15, 0), 45, new DateOnly(2026, 7, 25), "EA507", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 105m, null, null, "DXB", "AUH", 0, 0, 1, null },
                    { 19, 6, "Eiphorus Airlines", 4, new TimeOnly(15, 30, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5192), "[1,2,3,4,5,6,7]", 2, new TimeOnly(10, 0, 0), 330, new DateOnly(2026, 8, 1), "EA601", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 849m, "USD", 299m, null, null, "IST", "DXB", 0, 0, 1, null },
                    { 20, 5, "Eiphorus Airlines", 4, new TimeOnly(22, 0, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5206), "[1,2,3,4,5,6,7]", 2, new TimeOnly(16, 30, 0), 330, new DateOnly(2026, 8, 10), "EA603", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 899m, "USD", 319m, 1499m, null, "IST", "DXB", 0, 0, 1, null },
                    { 21, 7, "Eiphorus Airlines", 2, new TimeOnly(6, 30, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5221), "[1,2,3,4,5,6,7]", 4, new TimeOnly(3, 0, 0), 330, new DateOnly(2026, 8, 5), "EA611", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 829m, "USD", 289m, null, null, "DXB", "IST", 0, 0, 1, null },
                    { 22, 8, "Eiphorus Airlines", 10, new TimeOnly(12, 30, 0), new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5266), "[1,2,3,4,5,6,7]", 4, new TimeOnly(8, 0, 0), 450, new DateOnly(2026, 9, 10), "EA701", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 1899m, "USD", 599m, 3499m, null, "DXB", "LHR", 0, 0, 1, null }
                });
        }
    }
}
