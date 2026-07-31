using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCabinClassToSeatHold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add CabinClass column to SeatHolds.
            // Default value 'Economy' ensures existing rows get a safe value;
            // new rows always supply the cabin class explicitly.
            migrationBuilder.AddColumn<string>(
                name: "CabinClass",
                table: "SeatHolds",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Economy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CabinClass",
                table: "SeatHolds");
        }
    }
}
