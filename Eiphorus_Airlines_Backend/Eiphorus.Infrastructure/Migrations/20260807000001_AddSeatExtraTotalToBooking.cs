using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSeatExtraTotalToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SeatExtraTotal",
                table: "Bookings",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SeatExtraTotal",
                table: "Bookings");
        }
    }
}
