using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationPolicyToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PolicyAcceptedAt",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PolicyAllowCancellationAfterCheckin",
                table: "Bookings",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PolicyAllowCancellationUnder3h",
                table: "Bookings",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PolicyRefund24hTo7d",
                table: "Bookings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PolicyRefund3hTo24h",
                table: "Bookings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PolicyRefundOver7Days",
                table: "Bookings",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ExchangeRates",
                keyColumn: "Id",
                keyValue: 1,
                column: "UpdatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 172, DateTimeKind.Utc).AddTicks(4928));

            migrationBuilder.UpdateData(
                table: "ExchangeRates",
                keyColumn: "Id",
                keyValue: 2,
                column: "UpdatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 172, DateTimeKind.Utc).AddTicks(4931));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 182, DateTimeKind.Utc).AddTicks(7192));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 182, DateTimeKind.Utc).AddTicks(7313));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 182, DateTimeKind.Utc).AddTicks(7330));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 182, DateTimeKind.Utc).AddTicks(7343));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 182, DateTimeKind.Utc).AddTicks(7350));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 17, 43, 15, 182, DateTimeKind.Utc).AddTicks(7358));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PolicyAcceptedAt",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PolicyAllowCancellationAfterCheckin",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PolicyAllowCancellationUnder3h",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PolicyRefund24hTo7d",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PolicyRefund3hTo24h",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PolicyRefundOver7Days",
                table: "Bookings");

            migrationBuilder.UpdateData(
                table: "ExchangeRates",
                keyColumn: "Id",
                keyValue: 1,
                column: "UpdatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 988, DateTimeKind.Utc).AddTicks(9246));

            migrationBuilder.UpdateData(
                table: "ExchangeRates",
                keyColumn: "Id",
                keyValue: 2,
                column: "UpdatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 988, DateTimeKind.Utc).AddTicks(9249));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 999, DateTimeKind.Utc).AddTicks(7736));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 999, DateTimeKind.Utc).AddTicks(7877));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 999, DateTimeKind.Utc).AddTicks(7896));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 999, DateTimeKind.Utc).AddTicks(7911));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 999, DateTimeKind.Utc).AddTicks(7919));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 8, 7, 11, 37, 43, 999, DateTimeKind.Utc).AddTicks(7927));
        }
    }
}
