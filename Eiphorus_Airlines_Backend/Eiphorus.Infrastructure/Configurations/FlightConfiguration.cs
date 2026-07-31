using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class FlightConfiguration : IEntityTypeConfiguration<Flight>
{
    public void Configure(EntityTypeBuilder<Flight> builder)
    {
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Airline)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.FlightNumber)
            .IsRequired()
            .HasMaxLength(10);

        builder.HasIndex(f => f.FlightNumber)
            .IsUnique();

        builder.Property(f => f.RouteFrom).IsRequired().HasMaxLength(3);
        builder.Property(f => f.RouteTo).IsRequired().HasMaxLength(3);

        builder.Property(f => f.PriceCurrency).IsRequired().HasMaxLength(3);
        builder.Property(f => f.PriceEconomy).HasPrecision(10, 2);
        builder.Property(f => f.PricePremiumEconomy).HasPrecision(10, 2);
        builder.Property(f => f.PriceBusiness).HasPrecision(10, 2);
        builder.Property(f => f.PriceFirst).HasPrecision(10, 2);

        builder.Property(f => f.DaysOfWeekJson)
            .IsRequired()
            .HasMaxLength(50);

        // New fields for dynamic flight management
        builder.Property(f => f.FlightDate)
            .IsRequired(); // FlightDate is non-nullable in entity

        builder.Property(f => f.FlightScheduleId)
            .IsRequired(false); // Nullable for legacy flights not generated from schedules

        builder.Property(f => f.AvailableSeats)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(f => f.TotalSeats)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(f => f.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // Note: UpdatedAt is nullable in entity, so no IsRequired or default value

        // Relationships
        builder.HasOne(f => f.Aircraft)
            .WithMany(a => a.Flights)
            .HasForeignKey(f => f.AircraftId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.DepartureAirport)
            .WithMany(a => a.DepartureFlights)
            .HasForeignKey(f => f.DepartureAirportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.ArrivalAirport)
            .WithMany(a => a.ArrivalFlights)
            .HasForeignKey(f => f.ArrivalAirportId)
            .OnDelete(DeleteBehavior.Restrict);

        // Return leg airports — nullable FKs, no cascade to avoid multiple cascade paths
        builder.HasOne(f => f.ReturnDepartureAirport)
            .WithMany()
            .HasForeignKey(f => f.ReturnDepartureAirportId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasOne(f => f.ReturnArrivalAirport)
            .WithMany()
            .HasForeignKey(f => f.ReturnArrivalAirportId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasOne(f => f.FlightSchedule)
            .WithMany(s => s.GeneratedFlights)
            .HasForeignKey(f => f.FlightScheduleId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);

        // Index for efficient querying
        builder.HasIndex(f => f.FlightDate);
        builder.HasIndex(f => new { f.FlightDate, f.Status });
        builder.HasIndex(f => f.FlightScheduleId);
    }
}
