using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Eiphorus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Aircrafts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Aircrafts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Airports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    NameAz = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameRu = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CityAz = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CityEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CityRu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CountryAz = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CountryEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CountryRu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Airports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContactMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    PhoneCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExtraOptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExtraOptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AircraftCabins",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AircraftId = table.Column<int>(type: "int", nullable: false),
                    CabinClass = table.Column<int>(type: "int", nullable: false),
                    Layout = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Rows = table.Column<int>(type: "int", nullable: false),
                    SeatLettersJson = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WindowSeatsJson = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AisleSeatsJson = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MiddleSeatsJson = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AircraftCabins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AircraftCabins_Aircrafts_AircraftId",
                        column: x => x.AircraftId,
                        principalTable: "Aircrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FlightSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Airline = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FlightNumberPrefix = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DepartureAirportId = table.Column<int>(type: "int", nullable: false),
                    ArrivalAirportId = table.Column<int>(type: "int", nullable: false),
                    DepartureTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    ArrivalTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: false),
                    DaysOfWeekJson = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AircraftId = table.Column<int>(type: "int", nullable: false),
                    PriceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PriceEconomy = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PricePremiumEconomy = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PriceBusiness = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PriceFirst = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    TripType = table.Column<int>(type: "int", nullable: false),
                    Stops = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FlightSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FlightSchedules_Aircrafts_AircraftId",
                        column: x => x.AircraftId,
                        principalTable: "Aircrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FlightSchedules_Airports_ArrivalAirportId",
                        column: x => x.ArrivalAirportId,
                        principalTable: "Airports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FlightSchedules_Airports_DepartureAirportId",
                        column: x => x.DepartureAirportId,
                        principalTable: "Airports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ParticipantNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<int>(type: "int", nullable: false),
                    DocumentType = table.Column<int>(type: "int", nullable: false),
                    DocumentNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CitizenshipCountryCode = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    CountryId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Flights",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Airline = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FlightNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FlightScheduleId = table.Column<int>(type: "int", nullable: true),
                    FlightDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RouteFrom = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    RouteTo = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    DepartureTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    ArrivalTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    PriceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PriceEconomy = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PricePremiumEconomy = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PriceBusiness = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PriceFirst = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    TripType = table.Column<int>(type: "int", nullable: false),
                    OperationStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OperationEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DaysOfWeekJson = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Stops = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AvailableSeats = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    TotalSeats = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    AircraftId = table.Column<int>(type: "int", nullable: false),
                    DepartureAirportId = table.Column<int>(type: "int", nullable: false),
                    ArrivalAirportId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Flights", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Flights_Aircrafts_AircraftId",
                        column: x => x.AircraftId,
                        principalTable: "Aircrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Flights_Airports_ArrivalAirportId",
                        column: x => x.ArrivalAirportId,
                        principalTable: "Airports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Flights_Airports_DepartureAirportId",
                        column: x => x.DepartureAirportId,
                        principalTable: "Airports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Flights_FlightSchedules_FlightScheduleId",
                        column: x => x.FlightScheduleId,
                        principalTable: "FlightSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChatConversations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    SessionId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatConversations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatConversations_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Token = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Bookings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookingReference = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FlightId = table.Column<int>(type: "int", nullable: false),
                    CabinClass = table.Column<int>(type: "int", nullable: false),
                    TripType = table.Column<int>(type: "int", nullable: false),
                    PassengerCount = table.Column<int>(type: "int", nullable: false),
                    DepartureDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReturnDate = table.Column<DateOnly>(type: "date", nullable: true),
                    SelectedSeat = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    SelectedSeatType = table.Column<int>(type: "int", nullable: true),
                    TicketPrice = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    ExtrasTotal = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bookings_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bookings_Flights_FlightId",
                        column: x => x.FlightId,
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Seats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FlightId = table.Column<int>(type: "int", nullable: false),
                    Row = table.Column<int>(type: "int", nullable: false),
                    Letter = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    CabinClass = table.Column<int>(type: "int", nullable: false),
                    SeatType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ExtraPrice = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Seats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Seats_Flights_FlightId",
                        column: x => x.FlightId,
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversationId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DetectedLanguage = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "en"),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatMessages_ChatConversations_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "ChatConversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BookingExtras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookingId = table.Column<int>(type: "int", nullable: false),
                    ExtraOptionId = table.Column<int>(type: "int", nullable: false),
                    PriceSnapshot = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingExtras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingExtras_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookingExtras_ExtraOptions_ExtraOptionId",
                        column: x => x.ExtraOptionId,
                        principalTable: "ExtraOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SeatReservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FlightId = table.Column<int>(type: "int", nullable: false),
                    BookingId = table.Column<int>(type: "int", nullable: false),
                    SeatId = table.Column<int>(type: "int", nullable: false),
                    SeatCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CabinClass = table.Column<int>(type: "int", nullable: false),
                    SeatType = table.Column<int>(type: "int", nullable: false),
                    SeatPrice = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    PassengerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PassengerDocument = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsConfirmed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsCheckedIn = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeatReservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SeatReservations_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SeatReservations_Flights_FlightId",
                        column: x => x.FlightId,
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SeatReservations_Seats_SeatId",
                        column: x => x.SeatId,
                        principalTable: "Seats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Aircrafts",
                columns: new[] { "Id", "Model" },
                values: new object[,]
                {
                    { 1, "Airbus A320" },
                    { 2, "Airbus A321" },
                    { 3, "Airbus A330" },
                    { 4, "Boeing 737-800" },
                    { 5, "Boeing 777-300ER" }
                });

            migrationBuilder.InsertData(
                table: "Airports",
                columns: new[] { "Id", "CityAz", "CityEn", "CityRu", "Code", "CountryAz", "CountryEn", "CountryRu", "NameAz", "NameEn", "NameRu" },
                values: new object[,]
                {
                    { 1, "Bakı", "Baku", "Баку", "GYD", "Azərbaycan", "Azerbaijan", "Азербайджан", "Heydər Əliyev Beynəlxalq Hava Limanı", "Heydar Aliyev International Airport", "Международный аэропорт Гейдар Алиев" },
                    { 2, "İstanbul", "Istanbul", "Стамбул", "IST", "Türkiyə", "Turkey", "Турция", "İstanbul Hava Limanı", "Istanbul Airport", "Стамбульский аэропорт" },
                    { 3, "İstanbul", "Istanbul", "Стамбул", "SAW", "Türkiyə", "Turkey", "Турция", "Sabiha Gökçen Beynəlxalq Hava Limanı", "Sabiha Gokcen International Airport", "Международный аэропорт имени Сабихи Гёкчен" },
                    { 4, "Dubay", "Dubai", "Дубай", "DXB", "BƏƏ", "United Arab Emirates", "Объединённые Арабские Эмираты", "Dubay Beynəlxalq Hava Limanı", "Dubai International Airport", "Международный аэропорт Дубай" },
                    { 5, "Əbu-Dabi", "Abu Dhabi", "Абу-Даби", "AUH", "BƏƏ", "United Arab Emirates", "Объединённые Арабские Эмираты", "Zayed Beynəlxalq Hava Limanı", "Zayed International Airport", "Международный аэропорт имени Заида" },
                    { 6, "Doha", "Doha", "Доха", "DOH", "Qətər", "Qatar", "Катар", "Həməd Beynəlxalq Hava Limanı", "Hamad International Airport", "Международный аэропорт Хамад" },
                    { 7, "Frankfurt", "Frankfurt", "Франкфурт", "FRA", "Almaniya", "Germany", "Германия", "Frankfurt Hava Limanı", "Frankfurt Airport", "Аэропорт Франкфурт" },
                    { 8, "Münhen", "Munich", "Мюнхен", "MUC", "Almaniya", "Germany", "Германия", "Münhen Beynəlxalq Hava Limanı", "Munich International Airport", "Международный аэропорт Мюнхен" },
                    { 9, "Paris", "Paris", "Париж", "CDG", "Fransa", "France", "Франция", "Şarl de Qoll Beynəlxalq Hava Limanı", "Charles de Gaulle Airport", "Международный аэропорт имени Шарля де Голля" },
                    { 10, "London", "London", "Лондон", "LHR", "Böyük Britaniya", "United Kingdom", "Великобритания", "Hitrou Hava Limanı", "Heathrow Airport", "Аэропорт Хитроу" },
                    { 11, "Amsterdam", "Amsterdam", "Амстердам", "AMS", "Niderland", "Netherlands", "Нидерланды", "Amsterdam Schiphol Hava Limanı", "Amsterdam Schiphol Airport", "Аэропорт Амстердам Схипхол" },
                    { 12, "Roma", "Rome", "Рим", "FCO", "İtaliya", "Italy", "Италия", "Leonardo da Vinçi-Fiumicino Hava Limanı", "Leonardo da Vinci–Fiumicino Airport", "Аэропорт имени Леонардо да Винчи — Фьюмичино" },
                    { 13, "Berlin", "Berlin", "Берлин", "BER", "Almaniya", "Germany", "Германия", "Berlin Brandenburg Hava Limanı", "Berlin Brandenburg Airport", "Аэропорт Берлин-Бранденбург" },
                    { 14, "Vyana", "Vienna", "Вена", "VIE", "Avstriya", "Austria", "Австрия", "Vyana Beynəlxalq Hava Limanı", "Vienna International Airport", "Венский международный аэропорт" },
                    { 15, "Nyu-York", "New York", "Нью-Йорк", "JFK", "ABŞ", "United States", "США", "Con Kennedi Beynəlxalq Hava Limanı", "John F. Kennedy International Airport", "Международный аэропорт имени Джона Кеннеди" },
                    { 16, "Los Anceles", "Los Angeles", "Лос-Анджелес", "LAX", "ABŞ", "United States", "США", "Los Anceles Beynəlxalq Hava Limanı", "Los Angeles International Airport", "Международный аэропорт Лос-Анджелес" },
                    { 17, "Çikaqo", "Chicago", "Чикаго", "ORD", "ABŞ", "United States", "США", "O'Hare Beynəlxalq Hava Limanı", "O'Hare International Airport", "Международный аэропорт О'Хара" },
                    { 18, "Toronto", "Toronto", "Торонто", "YYZ", "Kanada", "Canada", "Канада", "Toronto Pearson Beynəlxalq Hava Limanı", "Toronto Pearson International Airport", "Международный аэропорт Торонто Пирсон" },
                    { 19, "Tokio", "Tokyo", "Токио", "NRT", "Yaponiya", "Japan", "Япония", "Narita Beynəlxalq Hava Limanı", "Narita International Airport", "Международный аэропорт Нарита" },
                    { 20, "Tokio", "Tokyo", "Токио", "HND", "Yaponiya", "Japan", "Япония", "Haneda Beynəlxalq Hava Limanı", "Haneda International Airport", "Международный аэропорт Ханэда" },
                    { 21, "Sinqapur", "Singapore", "Сингапур", "SIN", "Sinqapur", "Singapore", "Сингапур", "Sinqapur Çanqi Hava Limanı", "Singapore Changi Airport", "Сингапурский аэропорт Чанги" },
                    { 22, "Banqkok", "Bangkok", "Бангкок", "BKK", "Tayland", "Thailand", "Таиланд", "Suvarnabhumi Beynəlxalq Hava Limanı", "Suvarnabhumi Airport", "Аэропорт Суварнабхуми" },
                    { 23, "Honq Konq", "Hong Kong", "Гонконг", "HKG", "Çin", "China", "Китай", "Honq Konq Beynəlxalq Hava Limanı", "Hong Kong International Airport", "Международный аэропорт Гонконг" },
                    { 24, "Şanxay", "Shanghai", "Шанхай", "PVG", "Çin", "China", "Китай", "Şanxay Pudong Beynəlxalq Hava Limanı", "Shanghai Pudong International Airport", "Международный аэропорт Шанхай Пудун" },
                    { 25, "Sidney", "Sydney", "Сидней", "SYD", "Avstraliya", "Australia", "Австралия", "Sidney Kingsford Smith Hava Limanı", "Sydney Kingsford Smith Airport", "Аэропорт Сидней Кингсфорд Смит" },
                    { 26, "Melburn", "Melbourne", "Мельбурн", "MEL", "Avstraliya", "Australia", "Австралия", "Melburn Hava Limanı", "Melbourne Airport", "Аэропорт Мельбурн" },
                    { 27, "Dehli", "Delhi", "Дели", "DEL", "Hindistan", "India", "Индия", "İndira Qandi Beynəlxalq Hava Limanı", "Indira Gandhi International Airport", "Международный аэропорт имени Индиры Ганди" },
                    { 28, "Mumbay", "Mumbai", "Мумбаи", "BOM", "Hindistan", "India", "Индия", "Çhatrapati Şivaci Maharaj Beynəlxalq Hava Limanı", "Chhatrapati Shivaji Maharaj International Airport", "Международный аэропорт имени Чхатрапати Шиваджи Махараджа" },
                    { 29, "Ər-Riyad", "Riyadh", "Эр-Рияд", "RUH", "Səudiyyə Ərəbistanı", "Saudi Arabia", "Саудовская Аравия", "Kral Xalid Beynəlxalq Hava Limanı", "King Khalid International Airport", "Международный аэропорт имени короля Халида" },
                    { 30, "Ciddə", "Jeddah", "Джидда", "JED", "Səudiyyə Ərəbistanı", "Saudi Arabia", "Саудовская Аравия", "Kral Əbdüləziz Beynəlxalq Hava Limanı", "King Abdulaziz International Airport", "Международный аэропорт имени короля Абдул-Азиза" },
                    { 31, "Qahirə", "Cairo", "Каир", "CAI", "Misir", "Egypt", "Египет", "Qahirə Beynəlxalq Hava Limanı", "Cairo International Airport", "Международный аэропорт Каир" },
                    { 32, "Afina", "Athens", "Афины", "ATH", "Yunanıstan", "Greece", "Греция", "Afina Beynəlxalq Hava Limanı", "Athens International Airport", "Международный аэропорт Афины" },
                    { 33, "Madrid", "Madrid", "Мадрид", "MAD", "İspaniya", "Spain", "Испания", "Adolfo Suares Madrid-Baraxas Hava Limanı", "Adolfo Suarez Madrid–Barajas Airport", "Аэропорт имени Адольфо Суареса Мадрид-Барахас" },
                    { 34, "Barselona", "Barcelona", "Барселона", "BCN", "İspaniya", "Spain", "Испания", "Barselona El Prat Hava Limanı", "Barcelona El Prat Airport", "Аэропорт Барселона Эль-Прат" },
                    { 35, "Brüssel", "Brussels", "Брюссель", "BRU", "Belçika", "Belgium", "Бельгия", "Brüssel Hava Limanı", "Brussels Airport", "Брюссельский аэропорт" },
                    { 36, "Kopenhagen", "Copenhagen", "Копенгаген", "CPH", "Danimarka", "Denmark", "Дания", "Kopenhagen Hava Limanı", "Copenhagen Airport", "Копенгагенский аэропорт" },
                    { 37, "Lissabon", "Lisbon", "Лиссабон", "LIS", "Portuqaliya", "Portugal", "Португалия", "Lissabon Humberto Delgado Hava Limanı", "Lisbon Humberto Delgado Airport", "Аэропорт имени Умберту Делгаду" },
                    { 38, "Porto", "Porto", "Порту", "OPO", "Portuqaliya", "Portugal", "Португалия", "Porto Fransisko Sá Karneiro Hava Limanı", "Porto Francisco Sa Carneiro Airport", "Аэропорт имени Франсишку Са Карнейру" },
                    { 39, "Dublin", "Dublin", "Дублин", "DUB", "İrlandiya", "Ireland", "Ирландия", "Dublin Hava Limanı", "Dublin Airport", "Дублинский аэропорт" },
                    { 40, "Praqa", "Prague", "Прага", "PRG", "Çexiya", "Czech Republic", "Чехия", "Praqa Vatslav Havel Hava Limanı", "Prague Vaclav Havel Airport", "Аэропорт имени Вацлава Гавела" },
                    { 41, "Budapeşt", "Budapest", "Будапешт", "BUD", "Macarıstan", "Hungary", "Венгрия", "Budapeşt Ferents List Hava Limanı", "Budapest Ferenc Liszt International Airport", "Международный аэропорт имени Ференца Листа" },
                    { 42, "Varşava", "Warsaw", "Варшава", "WAW", "Polşa", "Poland", "Польша", "Varşava Şopen Hava Limanı", "Warsaw Chopin Airport", "Аэропорт имени Фредерика Шопена" },
                    { 43, "Sofiya", "Sofia", "София", "SOF", "Bolqarıstan", "Bulgaria", "Болгария", "Sofiya Hava Limanı", "Sofia Airport", "Аэропорт София" },
                    { 44, "Buxarest", "Bucharest", "Бухарест", "OTP", "Rumıniya", "Romania", "Румыния", "Henri Koandă Beynəlxalq Hava Limanı", "Henri Coanda International Airport", "Международный аэропорт имени Анри Коанды" },
                    { 45, "Belqrad", "Belgrade", "Белград", "BEG", "Serbiya", "Serbia", "Сербия", "Nikola Tesla Belqrad Hava Limanı", "Belgrade Nikola Tesla Airport", "Аэропорт Белград имени Николы Теслы" },
                    { 46, "Zaqreb", "Zagreb", "Загреб", "ZAG", "Xorvatiya", "Croatia", "Хорватия", "Franjo Tuđman Zagreb Hava Limanı", "Franjo Tudman Zagreb Airport", "Аэропорт Загреб имени Франьо Туджмана" },
                    { 47, "Tirana", "Tirana", "Тирана", "TIA", "Albaniya", "Albania", "Албания", "Tirana Beynəlxalq Hava Limanı", "Tirana International Airport", "Международный аэропорт Тирана" },
                    { 48, "Skopye", "Skopje", "Скопье", "SKP", "Şimali Makedoniya", "North Macedonia", "Северная Македония", "Skopye Beynəlxalq Hava Limanı", "Skopje International Airport", "Международный аэропорт Скопье" },
                    { 49, "Almatı", "Almaty", "Алматы", "ALA", "Qazaxıstan", "Kazakhstan", "Казахстан", "Almatı Beynəlxalq Hava Limanı", "Almaty International Airport", "Международный аэропорт Алматы" },
                    { 50, "Astana", "Astana", "Астана", "NQZ", "Qazaxıstan", "Kazakhstan", "Казахстан", "Astana Beynəlxalq Hava Limanı", "Astana International Airport", "Международный аэропорт Астана" },
                    { 51, "Daşkənd", "Tashkent", "Ташкент", "TAS", "Özbəkistan", "Uzbekistan", "Узбекистан", "Daşkənd Beynəlxalq Hava Limanı", "Tashkent International Airport", "Международный аэропорт Ташкент" },
                    { 52, "Aşgabat", "Ashgabat", "Ашхабад", "ASB", "Türkmənistan", "Turkmenistan", "Туркменистан", "Aşgabat Beynəlxalq Hava Limanı", "Ashgabat International Airport", "Международный аэропорт Ашхабад" },
                    { 53, "Düşənbə", "Dushanbe", "Душанбе", "DYU", "Tacikistan", "Tajikistan", "Таджикистан", "Düşənbə Beynəlxalq Hava Limanı", "Dushanbe International Airport", "Международный аэропорт Душанбе" },
                    { 54, "Bişkek", "Bishkek", "Бишкек", "FRU", "Qırğızıstan", "Kyrgyzstan", "Кыргызстан", "Manas Beynəlxalq Hava Limanı", "Manas International Airport", "Международный аэропорт Манас" },
                    { 55, "Tehran", "Tehran", "Тегеран", "IKA", "İran", "Iran", "Иран", "İmam Xomeyni Beynəlxalq Hava Limanı", "Imam Khomeini International Airport", "Международный аэропорт имени Имама Хомейни" },
                    { 56, "Tehran", "Tehran", "Тегеран", "THR", "İran", "Iran", "Иран", "Mehrabad Beynəlxalq Hava Limanı", "Mehrabad International Airport", "Международный аэропорт Мехрабад" },
                    { 57, "Təbriz", "Tabriz", "Тебриз", "TBZ", "İran", "Iran", "Иран", "Təbriz Beynəlxalq Hava Limanı", "Tabriz International Airport", "Международный аэропорт Тебриз" },
                    { 58, "Bağdad", "Baghdad", "Багдад", "BGW", "İraq", "Iraq", "Ирак", "Bağdad Beynəlxalq Hava Limanı", "Baghdad International Airport", "Международный аэропорт Багдад" },
                    { 59, "Ərbil", "Erbil", "Эрбиль", "EBL", "İraq", "Iraq", "Ирак", "Ərbil Beynəlxalq Hava Limanı", "Erbil International Airport", "Международный аэропорт Эрбиль" },
                    { 60, "Şarja", "Sharjah", "Шарджа", "SHJ", "BƏƏ", "United Arab Emirates", "Объединённые Арабские Эмираты", "Şarja Beynəlxalq Hava Limanı", "Sharjah International Airport", "Международный аэропорт Шарджа" },
                    { 61, "Küveyt", "Kuwait City", "Кувейт", "KWI", "Küveyt", "Kuwait", "Кувейт", "Küveyt Beynəlxalq Hava Limanı", "Kuwait International Airport", "Международный аэропорт Кувейт" },
                    { 62, "Maskat", "Muscat", "Маскат", "MCT", "Oman", "Oman", "Оман", "Maskat Beynəlxalq Hava Limanı", "Muscat International Airport", "Международный аэропорт Маскат" },
                    { 63, "Manama", "Manama", "Манама", "BAH", "Bəhreyn", "Bahrain", "Бахрейн", "Bəhreyn Beynəlxalq Hava Limanı", "Bahrain International Airport", "Международный аэропорт Бахрейн" },
                    { 64, "Əmman", "Amman", "Амман", "AMM", "İordaniya", "Jordan", "Иордания", "Kral Hüseyn Beynəlxalq Hava Limanı", "Queen Alia International Airport", "Международный аэропорт имени короля Хусейна" },
                    { 65, "Beyrut", "Beirut", "Бейрут", "BEY", "Livan", "Lebanon", "Ливан", "Rafik Hariri Beynəlxalq Hava Limanı", "Rafic Hariri International Airport", "Международный аэропорт имени Рафика Харири" },
                    { 66, "Tel-Əviv", "Tel Aviv", "Тель-Авив", "TLV", "İsrail", "Israel", "Израиль", "Ben Qurion Beynəlxalq Hava Limanı", "Ben Gurion International Airport", "Международный аэропорт Бен-Гурион" },
                    { 67, "Kasablanka", "Casablanca", "Касабланка", "CMN", "Mərakeş", "Morocco", "Марокко", "Məhəmməd V Beynəlxalq Hava Limanı", "Mohammed V International Airport", "Международный аэропорт имени Мухаммеда V" },
                    { 68, "Əlcəzair", "Algiers", "Алжир", "ALG", "Əlcəzair", "Algeria", "Алжир", "Hüari Bumedien Hava Limanı", "Houari Boumediene Airport", "Аэропорт имени Хуари Бумедьена" },
                    { 69, "Edinburq", "Edinburgh", "Эдинбург", "EDI", "Böyük Britaniya", "United Kingdom", "Великобритания", "Edinburq Hava Limanı", "Edinburgh Airport", "Аэропорт Эдинбург" },
                    { 70, "Mançester", "Manchester", "Манчестер", "MAN", "Böyük Britaniya", "United Kingdom", "Великобритания", "Mançester Hava Limanı", "Manchester Airport", "Аэропорт Манчестер" },
                    { 71, "Qlazqo", "Glasgow", "Глазго", "GLA", "Böyük Britaniya", "United Kingdom", "Великобритания", "Qlazqo Hava Limanı", "Glasgow Airport", "Аэропорт Глазго" },
                    { 72, "Sürix", "Zurich", "Цюрих", "ZRH", "İsveçrə", "Switzerland", "Швейцария", "Sürix Hava Limanı", "Zurich Airport", "Цюрихский аэропорт" },
                    { 73, "Stokholm", "Stockholm", "Стокгольм", "ARN", "İsveç", "Sweden", "Швеция", "Stokholm Arlanda Hava Limanı", "Stockholm Arlanda Airport", "Аэропорт Стокгольм Арланда" },
                    { 74, "Oslo", "Oslo", "Осло", "OSL", "Norveç", "Norway", "Норвегия", "Oslo Qardermoen Hava Limanı", "Oslo Gardermoen Airport", "Аэропорт Осло Гардермуэн" },
                    { 75, "Helsinki", "Helsinki", "Хельсинки", "HEL", "Finlandiya", "Finland", "Финляндия", "Helsinki-Vantaa Hava Limanı", "Helsinki-Vantaa Airport", "Аэропорт Хельсинки-Вантаа" },
                    { 76, "Vaşinqton", "Washington", "Вашингтон", "IAD", "ABŞ", "United States", "США", "Vaşinqton Dulles Beynəlxalq Hava Limanı", "Washington Dulles International Airport", "Международный аэропорт Вашингтон Даллес" },
                    { 77, "San-Fransisko", "San Francisco", "Сан-Франциско", "SFO", "ABŞ", "United States", "США", "San-Fransisko Beynəlxalq Hava Limanı", "San Francisco International Airport", "Международный аэропорт Сан-Франциско" },
                    { 78, "Seul", "Seoul", "Сеул", "ICN", "Cənubi Koreya", "South Korea", "Южная Корея", "İnçon Beynəlxalq Hava Limanı", "Incheon International Airport", "Международный аэропорт Инчхон" },
                    { 79, "Pekin", "Beijing", "Пекин", "PEK", "Çin", "China", "Китай", "Pekin Kapital Beynəlxalq Hava Limanı", "Beijing Capital International Airport", "Международный аэропорт Пекин Столичный" },
                    { 80, "London", "London", "Лондон", "LGW", "Böyük Britaniya", "United Kingdom", "Великобритания", "Qetvikk Hava Limanı", "Gatwick Airport", "Аэропорт Гатвик" },
                    { 81, "Paris", "Paris", "Париж", "ORY", "Fransa", "France", "Франция", "Orli Hava Limanı", "Orly Airport", "Аэропорт Орли" },
                    { 82, "Milan", "Milan", "Милан", "MXP", "İtaliya", "Italy", "Италия", "Milan Malpensa Hava Limanı", "Milan Malpensa Airport", "Аэропорт Милан Мальпенса" },
                    { 83, "Milan", "Milan", "Милан", "LIN", "İtaliya", "Italy", "Италия", "Milan Linate Hava Limanı", "Milan Linate Airport", "Аэропорт Милан Линате" },
                    { 84, "Venesiya", "Venice", "Венеция", "VCE", "İtaliya", "Italy", "Италия", "Venesiya Marko Polo Hava Limanı", "Venice Marco Polo Airport", "Аэропорт Венеция Марко Поло" },
                    { 85, "Neapol", "Naples", "Неаполь", "NAP", "İtaliya", "Italy", "Италия", "Neapol Beynəlxalq Hava Limanı", "Naples International Airport", "Международный аэропорт Неаполь" },
                    { 86, "Cenevrə", "Geneva", "Женева", "GVA", "İsveçrə", "Switzerland", "Швейцария", "Cenevrə Hava Limanı", "Geneva Airport", "Аэропорт Женева" },
                    { 87, "Bazel", "Basel", "Базель", "BSL", "İsveçrə", "Switzerland", "Швейцария", "Bazel-Miluz-Frayburq Hava Limanı", "EuroAirport Basel-Mulhouse-Freiburg", "Аэропорт Базель-Мюлуз-Фрайбург" },
                    { 88, "Mayami", "Miami", "Майами", "MIA", "ABŞ", "United States", "США", "Mayami Beynəlxalq Hava Limanı", "Miami International Airport", "Международный аэропорт Майами" },
                    { 89, "Atlanta", "Atlanta", "Атланта", "ATL", "ABŞ", "United States", "США", "Hartsfild-Cekson Atlanta Beynəlxalq Hava Limanı", "Hartsfield-Jackson Atlanta International Airport", "Международный аэропорт Хартсфилд-Джексон Атланта" },
                    { 90, "Dallas", "Dallas", "Даллас", "DFW", "ABŞ", "United States", "США", "Dallas/Fort Uort Beynəlxalq Hava Limanı", "Dallas/Fort Worth International Airport", "Международный аэропорт Даллас/Форт-Уэрт" },
                    { 91, "Sietl", "Seattle", "Сиэтл", "SEA", "ABŞ", "United States", "США", "Sietl-Takoma Beynəlxalq Hava Limanı", "Seattle-Tacoma International Airport", "Международный аэропорт Сиэтл-Такома" },
                    { 92, "Las Veqas", "Las Vegas", "Лас-Вегас", "LAS", "ABŞ", "United States", "США", "Harri Rid Beynəlxalq Hava Limanı", "Harry Reid International Airport", "Международный аэропорт Гарри Рида" },
                    { 93, "Vankuver", "Vancouver", "Ванкувер", "YVR", "Kanada", "Canada", "Канада", "Vankuver Beynəlxalq Hava Limanı", "Vancouver International Airport", "Международный аэропорт Ванкувер" },
                    { 94, "Montreal", "Montreal", "Монреаль", "YUL", "Kanada", "Canada", "Канада", "Montreal-Pyer Eliot Trüdo Beynəlxalq Hava Limanı", "Montreal-Pierre Elliott Trudeau International Airport", "Международный аэропорт Монреаль-Трюдо" },
                    { 95, "San-Paulu", "Sao Paulo", "Сан-Паулу", "GRU", "Braziliya", "Brazil", "Бразилия", "San-Paulu-Quarulos Beynəlxalq Hava Limanı", "Sao Paulo-Guarulhos International Airport", "Международный аэропорт Сан-Паулу-Гуарульос" },
                    { 96, "Rio-de-Janeyro", "Rio de Janeiro", "Рио-де-Жанейро", "GIG", "Braziliya", "Brazil", "Бразилия", "Rio-de-Janeyro-Qaleao Beynəlxalq Hava Limanı", "Rio de Janeiro-Galeao International Airport", "Международный аэропорт Рио-де-Жанейро-Галеан" },
                    { 97, "Meksiko Siti", "Mexico City", "Мехико", "MEX", "Meksika", "Mexico", "Мексика", "Meksiko Siti Beynəlxalq Hava Limanı", "Mexico City International Airport", "Международный аэропорт Мехико" },
                    { 98, "Santyaqo", "Santiago", "Сантьяго", "SCL", "Çili", "Chile", "Чили", "Arturo Merino Benitez Beynəlxalq Hava Limanı", "Arturo Merino Benitez International Airport", "Международный аэропорт Артуро Мерино Бенитес" },
                    { 99, "Buenos-Ayres", "Buenos Aires", "Буэнос-Айрес", "EZE", "Argentina", "Argentina", "Аргентина", "Ministro Pistarini Beynəlxalq Hava Limanı", "Ministro Pistarini International Airport", "Международный аэропорт Министро Пистарини" },
                    { 100, "Baqota", "Bogota", "Богота", "BOG", "Kolumbiya", "Colombia", "Колумбия", "El Dorado Beynəlxalq Hava Limanı", "El Dorado International Airport", "Международный аэропорт Эльдорадо" }
                });

            migrationBuilder.InsertData(
                table: "Countries",
                columns: new[] { "Id", "Code", "PhoneCode" },
                values: new object[,]
                {
                    { 1, "AZ", "+994" },
                    { 2, "TR", "+90" },
                    { 3, "AE", "+971" },
                    { 4, "GB", "+44" },
                    { 5, "US", "+1" },
                    { 6, "DE", "+49" },
                    { 7, "FR", "+33" },
                    { 8, "RU", "+7" },
                    { 9, "JP", "+81" },
                    { 10, "CN", "+86" },
                    { 11, "AU", "+61" },
                    { 12, "CA", "+1" },
                    { 13, "IN", "+91" },
                    { 14, "SA", "+966" },
                    { 15, "QA", "+974" },
                    { 16, "KZ", "+7" },
                    { 17, "GE", "+995" },
                    { 18, "UA", "+380" },
                    { 19, "PL", "+48" },
                    { 20, "IT", "+39" }
                });

            migrationBuilder.InsertData(
                table: "ExtraOptions",
                columns: new[] { "Id", "Category", "Description", "Price", "Title" },
                values: new object[,]
                {
                    { 1, 0, "Travel with your standard baggage allowance.", 0m, "No extra baggage" },
                    { 2, 0, "One additional checked baggage.", 35m, "20 kg Checked Bag" },
                    { 3, 0, "Maximum baggage allowance.", 60m, "32 kg Checked Bag" },
                    { 4, 1, "Included with your ticket.", 0m, "Standard Meal" },
                    { 5, 1, "Fresh vegetarian menu.", 12m, "Vegetarian Meal" },
                    { 6, 1, "Chef's special selection.", 25m, "Premium Meal" },
                    { 7, 2, "No additional service.", 0m, "No assistance" },
                    { 8, 2, "Airport wheelchair support.", 0m, "Wheelchair Assistance" },
                    { 9, 2, "Additional airport assistance.", 0m, "Medical Assistance" }
                });

            migrationBuilder.InsertData(
                table: "AircraftCabins",
                columns: new[] { "Id", "AircraftId", "AisleSeatsJson", "CabinClass", "Layout", "MiddleSeatsJson", "Rows", "SeatLettersJson", "WindowSeatsJson" },
                values: new object[,]
                {
                    { 1, 1, "[\"C\",\"D\"]", 0, "3-3", "[\"B\",\"E\"]", 30, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]", "[\"A\",\"F\"]" },
                    { 2, 1, "[\"C\",\"D\"]", 2, "2-2", "[]", 5, "[\"A\",\"C\",\"D\",\"F\"]", "[\"A\",\"F\"]" },
                    { 3, 2, "[\"C\",\"D\"]", 0, "3-3", "[\"B\",\"E\"]", 35, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]", "[\"A\",\"F\"]" },
                    { 4, 2, "[\"C\",\"D\"]", 2, "2-2", "[]", 7, "[\"A\",\"C\",\"D\",\"F\"]", "[\"A\",\"F\"]" },
                    { 5, 3, "[\"D\",\"G\"]", 0, "2-4-2", "[\"B\",\"E\",\"F\",\"J\"]", 40, "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 6, 3, "[\"C\",\"H\"]", 1, "2-3-2", "[\"D\",\"E\",\"F\"]", 6, "[\"A\",\"C\",\"D\",\"E\",\"F\",\"H\",\"K\"]", "[\"A\",\"K\"]" },
                    { 7, 3, "[\"D\",\"G\"]", 2, "1-2-1", "[]", 8, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 8, 4, "[\"C\",\"D\"]", 0, "3-3", "[\"B\",\"E\"]", 30, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\"]", "[\"A\",\"F\"]" },
                    { 9, 4, "[\"C\",\"D\"]", 2, "2-2", "[]", 4, "[\"A\",\"C\",\"D\",\"F\"]", "[\"A\",\"F\"]" },
                    { 10, 5, "[\"C\",\"D\",\"G\",\"H\"]", 0, "3-4-3", "[\"B\",\"E\",\"F\",\"J\"]", 45, "[\"A\",\"B\",\"C\",\"D\",\"E\",\"F\",\"G\",\"H\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 11, 5, "[\"D\",\"G\"]", 1, "2-4-2", "[\"B\",\"E\",\"F\",\"J\"]", 8, "[\"A\",\"B\",\"D\",\"E\",\"F\",\"G\",\"J\",\"K\"]", "[\"A\",\"K\"]" },
                    { 12, 5, "[\"D\",\"G\"]", 2, "1-2-1", "[]", 10, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" },
                    { 13, 5, "[\"D\",\"G\"]", 3, "1-2-1", "[]", 2, "[\"A\",\"D\",\"G\",\"K\"]", "[\"A\",\"K\"]" }
                });

            migrationBuilder.InsertData(
                table: "Flights",
                columns: new[] { "Id", "AircraftId", "Airline", "ArrivalAirportId", "ArrivalTime", "CreatedAt", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightDate", "FlightNumber", "FlightScheduleId", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceCurrency", "PriceEconomy", "PriceFirst", "PricePremiumEconomy", "RouteFrom", "RouteTo", "Status", "Stops", "TripType", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, 1, "Eiphorus Airlines", 2, new TimeOnly(9, 55, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3477), "[1,2,3,4,5,6,7]", 1, new TimeOnly(7, 30, 0), 145, new DateOnly(1, 1, 1), "EA201", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 179m, null, null, "GYD", "IST", 0, 1, 1, null },
                    { 2, 2, "Eiphorus Airlines", 2, new TimeOnly(15, 45, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3600), "[1,2,3,4,5,6,7]", 1, new TimeOnly(13, 20, 0), 155, new DateOnly(1, 1, 1), "EA203", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 199m, null, null, "GYD", "IST", 0, 0, 1, null },
                    { 3, 4, "Eiphorus Airlines", 2, new TimeOnly(22, 40, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3608), "[1,2,3,4,5,6,7]", 1, new TimeOnly(20, 15, 0), 165, new DateOnly(1, 1, 1), "EA205", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 219m, null, null, "GYD", "IST", 0, 2, 1, null },
                    { 4, 2, "Eiphorus Airlines", 3, new TimeOnly(12, 35, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3614), "[1,2,3,4,5,6,7]", 1, new TimeOnly(10, 10, 0), 175, new DateOnly(1, 1, 1), "EA221", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 269m, "GYD", "SAW", 0, 1, 1, null },
                    { 5, 3, "Eiphorus Airlines", 3, new TimeOnly(18, 5, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3620), "[1,2,3,4,5,6,7]", 1, new TimeOnly(15, 40, 0), 180, new DateOnly(1, 1, 1), "EA223", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 749m, null, "GYD", "SAW", 0, 0, 1, null },
                    { 6, 5, "Eiphorus Airlines", 3, new TimeOnly(23, 45, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3626), "[1,2,3,4,5,6,7]", 1, new TimeOnly(21, 20, 0), 190, new DateOnly(1, 1, 1), "EA225", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 899m, null, "GYD", "SAW", 0, 2, 1, null },
                    { 7, 3, "Eiphorus Airlines", 4, new TimeOnly(11, 45, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3632), "[1,2,3,4,5,6,7]", 1, new TimeOnly(8, 30, 0), 200, new DateOnly(1, 1, 1), "EA301", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 349m, "GYD", "DXB", 0, 1, 1, null },
                    { 8, 2, "Eiphorus Airlines", 4, new TimeOnly(16, 25, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3638), "[1,2,3,4,5,6,7]", 1, new TimeOnly(13, 10, 0), 210, new DateOnly(1, 1, 1), "EA303", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 389m, "GYD", "DXB", 0, 0, 1, null },
                    { 9, 3, "Eiphorus Airlines", 4, new TimeOnly(20, 15, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3644), "[1,2,3,4,5,6,7]", 1, new TimeOnly(17, 0, 0), 220, new DateOnly(1, 1, 1), "EA305", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 559m, "USD", null, null, null, "GYD", "DXB", 0, 2, 1, null },
                    { 10, 5, "Eiphorus Airlines", 4, new TimeOnly(23, 55, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3650), "[1,2,3,4,5,6,7]", 1, new TimeOnly(20, 40, 0), 230, new DateOnly(1, 1, 1), "EA307", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 999m, null, "GYD", "DXB", 0, 1, 1, null },
                    { 11, 5, "Eiphorus Airlines", 4, new TimeOnly(2, 35, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3656), "[1,2,3,4,5,6,7]", 1, new TimeOnly(23, 20, 0), 240, new DateOnly(1, 1, 1), "EA309", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 1149m, null, "GYD", "DXB", 0, 0, 1, null },
                    { 12, 2, "Eiphorus Airlines", 5, new TimeOnly(20, 40, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3662), "[1,2,3,4,5,6,7]", 1, new TimeOnly(18, 30, 0), 250, new DateOnly(1, 1, 1), "EA410", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 369m, "USD", null, null, null, "GYD", "AUH", 0, 2, 1, null },
                    { 13, 3, "Eiphorus Airlines", 4, new TimeOnly(2, 35, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3668), "[1,2,3,4,5,6,7]", 1, new TimeOnly(23, 20, 0), 260, new DateOnly(1, 1, 1), "EA308", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 1129m, null, "GYD", "DXB", 0, 1, 0, null },
                    { 14, 3, "Eiphorus Airlines", 3, new TimeOnly(11, 45, 0), new DateTime(2026, 7, 25, 14, 34, 47, 936, DateTimeKind.Utc).AddTicks(3674), "[1,2,3,4,5,6,7]", 1, new TimeOnly(9, 20, 0), 270, new DateOnly(1, 1, 1), "EA227", null, new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 789m, null, "GYD", "SAW", 0, 0, 0, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AircraftCabins_AircraftId_CabinClass",
                table: "AircraftCabins",
                columns: new[] { "AircraftId", "CabinClass" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Aircrafts_Model",
                table: "Aircrafts",
                column: "Model",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Airports_Code",
                table: "Airports",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_CountryId",
                table: "AspNetUsers",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ParticipantNumber",
                table: "AspNetUsers",
                column: "ParticipantNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BookingExtras_BookingId",
                table: "BookingExtras",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingExtras_ExtraOptionId",
                table: "BookingExtras",
                column: "ExtraOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_BookingReference",
                table: "Bookings",
                column: "BookingReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_FlightId",
                table: "Bookings",
                column: "FlightId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_UserId",
                table: "Bookings",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatConversations_SessionId",
                table: "ChatConversations",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatConversations_UserId",
                table: "ChatConversations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_ConversationId",
                table: "ChatMessages",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Code",
                table: "Countries",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Flights_AircraftId",
                table: "Flights",
                column: "AircraftId");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_ArrivalAirportId",
                table: "Flights",
                column: "ArrivalAirportId");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_DepartureAirportId",
                table: "Flights",
                column: "DepartureAirportId");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_FlightDate",
                table: "Flights",
                column: "FlightDate");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_FlightDate_Status",
                table: "Flights",
                columns: new[] { "FlightDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Flights_FlightNumber",
                table: "Flights",
                column: "FlightNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Flights_FlightScheduleId",
                table: "Flights",
                column: "FlightScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_FlightSchedules_AircraftId",
                table: "FlightSchedules",
                column: "AircraftId");

            migrationBuilder.CreateIndex(
                name: "IX_FlightSchedules_ArrivalAirportId",
                table: "FlightSchedules",
                column: "ArrivalAirportId");

            migrationBuilder.CreateIndex(
                name: "IX_FlightSchedules_DepartureAirportId_ArrivalAirportId",
                table: "FlightSchedules",
                columns: new[] { "DepartureAirportId", "ArrivalAirportId" });

            migrationBuilder.CreateIndex(
                name: "IX_FlightSchedules_FlightNumberPrefix",
                table: "FlightSchedules",
                column: "FlightNumberPrefix");

            migrationBuilder.CreateIndex(
                name: "IX_FlightSchedules_IsActive",
                table: "FlightSchedules",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_FlightSchedules_ValidFrom_ValidTo",
                table: "FlightSchedules",
                columns: new[] { "ValidFrom", "ValidTo" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_Token",
                table: "RefreshTokens",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatReservations_BookingId",
                table: "SeatReservations",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatReservations_FlightId",
                table: "SeatReservations",
                column: "FlightId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatReservations_SeatId_FlightId",
                table: "SeatReservations",
                columns: new[] { "SeatId", "FlightId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Seats_FlightId_Row_Letter",
                table: "Seats",
                columns: new[] { "FlightId", "Row", "Letter" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AircraftCabins");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "BookingExtras");

            migrationBuilder.DropTable(
                name: "ChatMessages");

            migrationBuilder.DropTable(
                name: "ContactMessages");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "SeatReservations");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "ExtraOptions");

            migrationBuilder.DropTable(
                name: "ChatConversations");

            migrationBuilder.DropTable(
                name: "Bookings");

            migrationBuilder.DropTable(
                name: "Seats");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Flights");

            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropTable(
                name: "FlightSchedules");

            migrationBuilder.DropTable(
                name: "Aircrafts");

            migrationBuilder.DropTable(
                name: "Airports");
        }
    }
}
