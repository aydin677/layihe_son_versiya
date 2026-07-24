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
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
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
                name: "Flights",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Airline = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FlightNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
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
                    AircraftId = table.Column<int>(type: "int", nullable: false),
                    DepartureAirportId = table.Column<int>(type: "int", nullable: false),
                    ArrivalAirportId = table.Column<int>(type: "int", nullable: false)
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
                columns: new[] { "Id", "City", "Code", "Country", "Name" },
                values: new object[,]
                {
                    { 1, "Baku", "GYD", "Azerbaijan", "Heydar Aliyev International Airport" },
                    { 2, "Istanbul", "IST", "Turkey", "Istanbul Airport" },
                    { 3, "Istanbul", "SAW", "Turkey", "Sabiha Gokcen International Airport" },
                    { 4, "Dubai", "DXB", "United Arab Emirates", "Dubai International Airport" },
                    { 5, "Abu Dhabi", "AUH", "United Arab Emirates", "Zayed International Airport" },
                    { 6, "London", "LHR", "United Kingdom", "Heathrow Airport" },
                    { 7, "Paris", "CDG", "France", "Charles de Gaulle Airport" },
                    { 8, "Frankfurt", "FRA", "Germany", "Frankfurt Airport" },
                    { 9, "New York", "JFK", "United States", "John F. Kennedy International Airport" },
                    { 10, "Tokyo", "NRT", "Japan", "Narita International Airport" }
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
                columns: new[] { "Id", "AircraftId", "Airline", "ArrivalAirportId", "ArrivalTime", "DaysOfWeekJson", "DepartureAirportId", "DepartureTime", "DurationMinutes", "FlightNumber", "OperationEndDate", "OperationStartDate", "PriceBusiness", "PriceCurrency", "PriceEconomy", "PriceFirst", "PricePremiumEconomy", "RouteFrom", "RouteTo", "Status", "Stops", "TripType" },
                values: new object[,]
                {
                    { 1, 1, "Eiphorus Airlines", 2, new TimeOnly(9, 55, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(7, 30, 0), 145, "EA201", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 179m, null, null, "GYD", "IST", 0, 1, 1 },
                    { 2, 2, "Eiphorus Airlines", 2, new TimeOnly(15, 45, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(13, 20, 0), 155, "EA203", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 199m, null, null, "GYD", "IST", 0, 0, 1 },
                    { 3, 4, "Eiphorus Airlines", 2, new TimeOnly(22, 40, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(20, 15, 0), 165, "EA205", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", 219m, null, null, "GYD", "IST", 0, 2, 1 },
                    { 4, 2, "Eiphorus Airlines", 3, new TimeOnly(12, 35, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(10, 10, 0), 175, "EA221", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 269m, "GYD", "SAW", 0, 1, 1 },
                    { 5, 3, "Eiphorus Airlines", 3, new TimeOnly(18, 5, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(15, 40, 0), 180, "EA223", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 749m, null, "GYD", "SAW", 0, 0, 1 },
                    { 6, 5, "Eiphorus Airlines", 3, new TimeOnly(23, 45, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(21, 20, 0), 190, "EA225", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 899m, null, "GYD", "SAW", 0, 2, 1 },
                    { 7, 3, "Eiphorus Airlines", 4, new TimeOnly(11, 45, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(8, 30, 0), 200, "EA301", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 349m, "GYD", "DXB", 0, 1, 1 },
                    { 8, 2, "Eiphorus Airlines", 4, new TimeOnly(16, 25, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(13, 10, 0), 210, "EA303", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, null, 389m, "GYD", "DXB", 0, 0, 1 },
                    { 9, 3, "Eiphorus Airlines", 4, new TimeOnly(20, 15, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(17, 0, 0), 220, "EA305", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 559m, "USD", null, null, null, "GYD", "DXB", 0, 2, 1 },
                    { 10, 5, "Eiphorus Airlines", 4, new TimeOnly(23, 55, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(20, 40, 0), 230, "EA307", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 999m, null, "GYD", "DXB", 0, 1, 1 },
                    { 11, 5, "Eiphorus Airlines", 4, new TimeOnly(2, 35, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(23, 20, 0), 240, "EA309", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 1149m, null, "GYD", "DXB", 0, 0, 1 },
                    { 12, 2, "Eiphorus Airlines", 5, new TimeOnly(20, 40, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(18, 30, 0), 250, "EA410", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), 369m, "USD", null, null, null, "GYD", "AUH", 0, 2, 1 },
                    { 13, 3, "Eiphorus Airlines", 4, new TimeOnly(2, 35, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(23, 20, 0), 260, "EA308", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 1129m, null, "GYD", "DXB", 0, 1, 0 },
                    { 14, 3, "Eiphorus Airlines", 3, new TimeOnly(11, 45, 0), "[1,2,3,4,5,6,7]", 1, new TimeOnly(9, 20, 0), 270, "EA227", new DateOnly(2027, 12, 31), new DateOnly(2026, 1, 1), null, "USD", null, 789m, null, "GYD", "SAW", 0, 0, 0 }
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
                name: "IX_Flights_FlightNumber",
                table: "Flights",
                column: "FlightNumber",
                unique: true);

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
                name: "Seats");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "Bookings");

            migrationBuilder.DropTable(
                name: "ExtraOptions");

            migrationBuilder.DropTable(
                name: "ChatConversations");

            migrationBuilder.DropTable(
                name: "Flights");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Aircrafts");

            migrationBuilder.DropTable(
                name: "Airports");

            migrationBuilder.DropTable(
                name: "Countries");
        }
    }
}
