using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixSeatUniqueIndex_AddCabinClass : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Seats_FlightId_Row_Letter",
                table: "Seats");

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 53, 32, 542, DateTimeKind.Utc).AddTicks(8586));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 53, 32, 542, DateTimeKind.Utc).AddTicks(8713));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 53, 32, 542, DateTimeKind.Utc).AddTicks(8723));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 53, 32, 542, DateTimeKind.Utc).AddTicks(8730));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 53, 32, 542, DateTimeKind.Utc).AddTicks(8737));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 53, 32, 542, DateTimeKind.Utc).AddTicks(8744));

            migrationBuilder.CreateIndex(
                name: "IX_Seats_FlightId_CabinClass_Row_Letter",
                table: "Seats",
                columns: new[] { "FlightId", "CabinClass", "Row", "Letter" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Seats_FlightId_CabinClass_Row_Letter",
                table: "Seats");

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 3, 9, 221, DateTimeKind.Utc).AddTicks(3821));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 3, 9, 221, DateTimeKind.Utc).AddTicks(3945));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 3, 9, 221, DateTimeKind.Utc).AddTicks(3954));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 3, 9, 221, DateTimeKind.Utc).AddTicks(3961));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 3, 9, 221, DateTimeKind.Utc).AddTicks(3967));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 26, 4, 3, 9, 221, DateTimeKind.Utc).AddTicks(3973));

            migrationBuilder.CreateIndex(
                name: "IX_Seats_FlightId_Row_Letter",
                table: "Seats",
                columns: new[] { "FlightId", "Row", "Letter" },
                unique: true);
        }
    }
}
