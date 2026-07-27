using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ImproveFlightSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4759), new DateOnly(2026, 7, 25) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4950), new DateOnly(2026, 8, 15) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4969), new DateOnly(2026, 9, 10) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(4986), new DateOnly(2026, 7, 26) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5002), new DateOnly(2026, 8, 20) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5036), new DateOnly(2026, 9, 5) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5050), new DateOnly(2026, 7, 28) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5064), new DateOnly(2026, 8, 10) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5078), new DateOnly(2026, 9, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5092), new DateOnly(2026, 10, 5) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5106), new DateOnly(2026, 11, 15) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5121), new DateOnly(2026, 8, 5) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5287), new DateOnly(2026, 10, 15) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 50, 11, 372, DateTimeKind.Utc).AddTicks(5302), new DateOnly(2026, 11, 1) });

            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] { "Id", "AircraftId", "Airline", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "FlightScheduleId", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceCurrency", "PriceEconomy", "PriceFirst", "PricePremiumEconomy", "RouteFrom", "RouteTo", "Status", "Stops", "TripType", "UpdatedAt" },
                values: new object[,]
                {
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(3978), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4147), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4156), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4163), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4171), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4178), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4185), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4192), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4199), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4206), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4213), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4219), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4226), new DateOnly(1, 1, 1) });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "CreatedAt", "FlightDate" },
                values: new object[] { new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4264), new DateOnly(1, 1, 1) });
        }
    }
}
