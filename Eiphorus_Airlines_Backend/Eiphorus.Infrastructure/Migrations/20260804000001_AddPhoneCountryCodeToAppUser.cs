using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhoneCountryCodeToAppUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add the PhoneCountryCode column to AspNetUsers (AppUser).
            // Stores the ISO 3166-1 alpha-2 code of the phone country selected
            // during registration (e.g. "AZ"), so that GetCurrentUserAsync can
            // accurately split the stored PhoneNumber back into calling code +
            // subscriber without ambiguous length-based heuristics.
            // Default to empty string for existing rows (legacy behaviour retained
            // via fallback heuristic in GetCurrentUserAsync).
            migrationBuilder.AddColumn<string>(
                name:         "PhoneCountryCode",
                table:        "AspNetUsers",
                type:         "nvarchar(5)",
                maxLength:    5,
                nullable:     false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name:  "PhoneCountryCode",
                table: "AspNetUsers");
        }
    }
}
