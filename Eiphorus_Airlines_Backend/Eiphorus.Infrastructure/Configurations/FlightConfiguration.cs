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
    }
}
