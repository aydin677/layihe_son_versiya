using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class CabinPassengerReservationConfiguration
    : IEntityTypeConfiguration<CabinPassengerReservation>
{
    public void Configure(EntityTypeBuilder<CabinPassengerReservation> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.CabinClass)
               .IsRequired()
               .HasMaxLength(50);

        builder.Property(r => r.UserId)
               .IsRequired()
               .HasMaxLength(450);

        builder.HasOne(r => r.Flight)
               .WithMany()
               .HasForeignKey(r => r.FlightId)
               .OnDelete(DeleteBehavior.Restrict);

        // Fast lookup: "how many passengers are reserved for this flight+cabin right now?"
        builder.HasIndex(r => new { r.FlightId, r.CabinClass, r.ExpiresAtUtc });

        // One active (unconfirmed) reservation per user per flight+cabin at a time.
        // Filtered unique index — confirmed historical records are excluded.
        builder.HasIndex(r => new { r.FlightId, r.CabinClass, r.UserId })
               .IsUnique()
               .HasFilter("[IsConfirmed] = 0")
               .HasDatabaseName("IX_CabinPassengerReservations_Active");
    }
}
