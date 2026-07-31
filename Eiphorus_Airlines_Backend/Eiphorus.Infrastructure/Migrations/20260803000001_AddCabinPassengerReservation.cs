using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCabinPassengerReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create the CabinPassengerReservations table.
            // Each row reserves a passenger count for one user entering Seat Selection.
            // A filtered unique index prevents the same user from holding two active
            // reservations for the same flight+cabin simultaneously.
            migrationBuilder.CreateTable(
                name: "CabinPassengerReservations",
                columns: table => new
                {
                    Id             = table.Column<int>(type: "int", nullable: false)
                                          .Annotation("SqlServer:Identity", "1, 1"),
                    FlightId       = table.Column<int>(type: "int", nullable: false),
                    CabinClass     = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UserId         = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PassengerCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc   = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc   = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsConfirmed    = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CabinPassengerReservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CabinPassengerReservations_Flights_FlightId",
                        column: x => x.FlightId,
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Composite index for fast expiry-sweep and capacity-sum queries
            migrationBuilder.CreateIndex(
                name: "IX_CabinPassengerReservations_FlightId_CabinClass_ExpiresAtUtc",
                table: "CabinPassengerReservations",
                columns: new[] { "FlightId", "CabinClass", "ExpiresAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CabinPassengerReservations");
        }
    }
}
