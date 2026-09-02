using Eiphorus.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ── Business tables ──────────────────────────────────────
    public DbSet<Flight>           Flights           { get; set; }
    public DbSet<FlightSchedule>   FlightSchedules   { get; set; }
    public DbSet<Airport>          Airports          { get; set; }
    public DbSet<Aircraft>         Aircrafts         { get; set; }
    public DbSet<AircraftCabin>    AircraftCabins    { get; set; }
    public DbSet<Seat>             Seats             { get; set; }
    public DbSet<SeatHold>                    SeatHolds                    { get; set; }
    public DbSet<SeatReservation>             SeatReservations             { get; set; }
    public DbSet<CabinPassengerReservation>   CabinPassengerReservations   { get; set; }
    public DbSet<ExtraOption>      ExtraOptions      { get; set; }
    public DbSet<Booking>          Bookings          { get; set; }
    public DbSet<BookingExtra>     BookingExtras     { get; set; }
    public DbSet<Passenger>        Passengers        { get; set; }
    public DbSet<Country>          Countries         { get; set; }
    public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
    public DbSet<UserHiddenBooking> UserHiddenBookings { get; set; }

    // ── Auth & messaging ─────────────────────────────────────
    public DbSet<RefreshToken>     RefreshTokens     { get; set; }
    public DbSet<ContactMessage>   ContactMessages   { get; set; }
    public DbSet<ChatConversation> ChatConversations { get; set; }
    public DbSet<ChatMessage>      ChatMessages      { get; set; }

    // ── System configuration ─────────────────────────────────
    public DbSet<SystemSettings>   SystemSettings    { get; set; }
    public DbSet<ExchangeRate>     ExchangeRates     { get; set; }
    public DbSet<SeatTypePricing>  SeatTypePricings  { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        AppDbSeedData.Seed(modelBuilder);
    }
}
