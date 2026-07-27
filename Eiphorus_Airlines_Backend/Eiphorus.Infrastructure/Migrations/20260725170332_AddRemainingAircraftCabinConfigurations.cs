using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRemainingAircraftCabinConfigurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AircraftCabins",
                columns: new[] { "Id", "AircraftId", "AisleSeatsJson", "CabinClass", "Layout", "MiddleSeatsJson", "Rows", "SeatLettersJson", "WindowSeatsJson" },
                values: new object[,]
                {
                    { 14, 6, "[\"D\",\"G\"]", 0, "2-4-2", "[\"B\",\"E\",\"F\",\"J\"]", 38, "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 15, 6, "[\"C\",\"H\"]", 1, "2-3-2", "[\"D\",\"E\",\"F\"]", 5, "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]", "[\"A\",\"K\"]" },
                    { 16, 6, "[\"D\",\"G\"]", 2, "1-2-1", "[]", 9, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 17, 7, "[\"C\",\"D\",\"F\",\"G\"]", 0, "3-3-3", "[\"B\",\"E\",\"H\"]", 42, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\"]", "[\"A\",\"J\"]" },
                    { 18, 7, "[\"D\",\"G\"]", 1, "2-4-2", "[\"B\",\"E\",\"F\",\"J\"]", 7, "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 19, 7, "[\"D\",\"G\"]", 2, "1-2-1", "[]", 10, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 20, 8, "[\"C\",\"D\",\"G\",\"H\"]", 0, "3-4-3", "[\"B\",\"E\",\"F\",\"J\"]", 55, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 21, 8, "[\"D\",\"G\"]", 1, "2-4-2", "[\"B\",\"E\",\"F\",\"J\"]", 10, "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 22, 8, "[\"D\",\"G\"]", 2, "1-2-1", "[]", 12, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 23, 8, "[\"D\",\"G\"]", 3, "1-2-1", "[]", 3, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 24, 9, "[\"C\",\"D\"]", 0, "3-3", "[\"B\",\"E\"]", 32, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]", "[\"A\",\"F\"]" },
                    { 25, 9, "[\"C\",\"D\"]", 2, "2-2", "[]", 5, "[\"A\",\"C\",\"D\",\"F\"]", "[\"A\",\"F\"]" },
                    { 26, 10, "[\"C\",\"D\",\"G\",\"H\"]", 0, "3-4-3", "[\"B\",\"E\",\"F\",\"J\"]", 50, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 27, 10, "[\"D\",\"G\"]", 1, "2-4-2", "[\"B\",\"E\",\"F\",\"J\"]", 8, "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 28, 10, "[\"C\",\"D\",\"F\",\"G\"]", 2, "2-2-2", "[]", 11, "[\"A\",\"C\",\"D\",\"F\",\"G\",\"J\"]", "[\"A\",\"J\"]" },
                    { 29, 10, "[\"D\"]", 3, "1-1-1", "[]", 2, "[\"A\",\"D\",\"G\"]", "[\"A\",\"G\"]" },
                    { 30, 11, "[\"C\",\"D\",\"F\",\"G\"]", 0, "3-3-3", "[\"B\",\"E\",\"H\"]", 44, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\"]", "[\"A\",\"J\"]" },
                    { 31, 11, "[\"C\",\"H\"]", 1, "2-3-2", "[\"D\",\"E\",\"F\"]", 8, "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]", "[\"A\",\"K\"]" },
                    { 32, 11, "[\"D\",\"G\"]", 2, "1-2-1", "[]", 9, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 33, 12, "[\"C\",\"H\"]", 0, "2-3-2", "[\"D\",\"E\",\"F\"]", 36, "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]", "[\"A\",\"K\"]" },
                    { 34, 12, "[\"C\",\"D\",\"F\",\"G\"]", 2, "2-2-2", "[]", 6, "[\"A\",\"C\",\"D\",\"F\",\"G\",\"J\"]", "[\"A\",\"J\"]" },
                    { 35, 13, "[\"C\",\"D\"]", 0, "2-2", "[]", 25, "[\"A\",\"C\",\"D\",\"F\"]", "[\"A\",\"F\"]" },
                    { 36, 13, "[\"C\",\"D\"]", 2, "1-2", "[]", 4, "[\"A\",\"C\",\"D\"]", "[\"A\"]" }
                });

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(3978));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4147));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4156));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4163));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4171));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4178));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 7,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4185));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 8,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4192));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 9,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4199));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 10,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4206));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 11,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4213));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 12,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4219));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 13,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4226));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 14,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 17, 3, 31, 880, DateTimeKind.Utc).AddTicks(4264));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 31);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 32);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 33);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 34);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 35);

            migrationBuilder.DeleteData(
                table: "AircraftCabins",
                keyColumn: "Id",
                keyValue: 36);

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9408));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9527));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9536));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9542));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 5,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9548));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 6,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9599));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 7,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9606));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 8,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9613));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 9,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9619));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 10,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9626));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 11,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9632));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 12,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9638));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 13,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9644));

            migrationBuilder.UpdateData(
                table: "Flights",
                keyColumn: "Id",
                keyValue: 14,
                column: "CreatedAt",
                value: new DateTime(2026, 7, 25, 16, 25, 19, 824, DateTimeKind.Utc).AddTicks(9650));
        }
    }
}
