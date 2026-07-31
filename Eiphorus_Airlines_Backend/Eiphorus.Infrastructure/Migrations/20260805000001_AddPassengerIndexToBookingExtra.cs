using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPassengerIndexToBookingExtra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PassengerIndex: 0-based index of the passenger this extra belongs to.
            // Default 0 keeps all pre-existing rows assigned to the first passenger,
            // preserving backward compatibility with old single-passenger bookings.
            migrationBuilder.AddColumn<int>(
                name:         "PassengerIndex",
                table:        "BookingExtras",
                type:         "int",
                nullable:     false,
                defaultValue: 0);

            // Quantity: number of units for this line item (always 1 today, reserved
            // for future multi-unit baggage scenarios).
            // Default 1 keeps all pre-existing rows at a quantity of one.
            migrationBuilder.AddColumn<int>(
                name:         "Quantity",
                table:        "BookingExtras",
                type:         "int",
                nullable:     false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name:  "PassengerIndex",
                table: "BookingExtras");

            migrationBuilder.DropColumn(
                name:  "Quantity",
                table: "BookingExtras");
        }
    }
}
