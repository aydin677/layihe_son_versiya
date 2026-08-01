using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CascadeDeletePaymentTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop the existing RESTRICT FK
            migrationBuilder.DropForeignKey(
                name: "FK_PaymentTransactions_Bookings_BookingId",
                table: "PaymentTransactions");

            // Re-add with CASCADE so that deleting a Booking also deletes
            // its associated PaymentTransaction rows.
            migrationBuilder.AddForeignKey(
                name: "FK_PaymentTransactions_Bookings_BookingId",
                table: "PaymentTransactions",
                column: "BookingId",
                principalTable: "Bookings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revert to RESTRICT
            migrationBuilder.DropForeignKey(
                name: "FK_PaymentTransactions_Bookings_BookingId",
                table: "PaymentTransactions");

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentTransactions_Bookings_BookingId",
                table: "PaymentTransactions",
                column: "BookingId",
                principalTable: "Bookings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
