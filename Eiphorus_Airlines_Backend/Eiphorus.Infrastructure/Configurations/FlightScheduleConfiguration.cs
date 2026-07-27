using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class FlightScheduleConfiguration : IEntityTypeConfiguration<FlightSchedule>
{
    public void Configure(EntityTypeBuilder<FlightSchedule> builder)
    {
        builder.HasKey(fs => fs.Id);

        builder.Property(fs => fs.FlightNumberPrefix)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(fs => fs.Airline)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(fs => fs.DaysOfWeekJson)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(fs => fs.PriceCurrency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(fs => fs.PriceEconomy)
            .HasPrecision(10, 2);

        builder.Property(fs => fs.PricePremiumEconomy)
            .HasPrecision(10, 2);

        builder.Property(fs => fs.PriceBusiness)
            .HasPrecision(10, 2);

        builder.Property(fs => fs.PriceFirst)
            .HasPrecision(10, 2);

        builder.Property(fs => fs.ValidFrom)
            .IsRequired();

        builder.Property(fs => fs.ValidTo)
            .IsRequired();

        builder.Property(fs => fs.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(fs => fs.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // Note: UpdatedAt is nullable and should not have IsRequired or default value

        // Relationships
        builder.HasOne(fs => fs.Aircraft)
            .WithMany(a => a.FlightSchedules)
            .HasForeignKey(fs => fs.AircraftId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(fs => fs.DepartureAirport)
            .WithMany(a => a.DepartureSchedules)
            .HasForeignKey(fs => fs.DepartureAirportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(fs => fs.ArrivalAirport)
            .WithMany(a => a.ArrivalSchedules)
            .HasForeignKey(fs => fs.ArrivalAirportId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes for efficient querying
        builder.HasIndex(fs => fs.FlightNumberPrefix);
        builder.HasIndex(fs => new { fs.DepartureAirportId, fs.ArrivalAirportId });
        builder.HasIndex(fs => new { fs.ValidFrom, fs.ValidTo });
        builder.HasIndex(fs => fs.IsActive);
    }
}
