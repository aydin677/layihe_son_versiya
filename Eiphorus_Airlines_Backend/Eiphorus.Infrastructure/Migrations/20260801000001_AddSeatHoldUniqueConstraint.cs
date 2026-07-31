using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSeatHoldUniqueConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Database-level safety net: only one active (unconfirmed) hold per
            // seat per flight.  The application-layer SemaphoreSlim is the primary
            // guard; this filtered unique index is the fallback for edge cases
            // (multi-instance deployment, process restarts, EF change-tracking
            // anomalies) so a duplicate hold can never be inserted at the DB level.
            //
            // The filter [IsConfirmed] = 0 means confirmed (post-payment) rows are
            // excluded — a seat can accumulate multiple confirmed historical records
            // across different bookings (e.g. re-flights) without violating the index.
            migrationBuilder.Sql(@"
                CREATE UNIQUE INDEX IX_SeatHolds_FlightId_SeatId_Active
                ON SeatHolds (FlightId, SeatId)
                WHERE IsConfirmed = 0;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DROP INDEX IF EXISTS IX_SeatHolds_FlightId_SeatId_Active ON SeatHolds;
            ");
        }
    }
}
