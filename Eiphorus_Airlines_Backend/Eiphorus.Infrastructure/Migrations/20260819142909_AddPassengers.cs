using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations;

/// <summary>
/// Creates the persistence table for the existing Booking.Passengers model.
/// </summary>
public partial class AddPassengers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Passengers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                BookingId = table.Column<int>(type: "int", nullable: false),
                PassengerIndex = table.Column<int>(type: "int", nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                Gender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                Nationality = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                DocumentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                DocumentSubtype = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                FinCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                SerialNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                DocumentNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                DocumentExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                PhoneCountryCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                PhonePrefix = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                IsMinor = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Passengers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Passengers_Bookings_BookingId",
                    column: x => x.BookingId,
                    principalTable: "Bookings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Passengers_BookingId",
            table: "Passengers",
            column: "BookingId");

        migrationBuilder.CreateIndex(
            name: "IX_Passengers_BookingId_PassengerIndex",
            table: "Passengers",
            columns: new[] { "BookingId", "PassengerIndex" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Passengers");
    }
}
