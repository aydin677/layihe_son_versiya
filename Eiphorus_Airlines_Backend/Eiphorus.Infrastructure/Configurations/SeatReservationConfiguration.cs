using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class SeatReservationConfiguration : IEntityTypeConfiguration<SeatReservation>
{
    public void Configure(EntityTypeBuilder<SeatReservation> builder)
    {
        builder.HasKey(sr => sr.Id);

        builder.Property(sr => sr.SeatCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(sr => sr.CabinClass)
            .IsRequired();

        builder.Property(sr => sr.SeatType)
            .IsRequired();

        builder.Property(sr => sr.SeatPrice)
            .HasPrecision(10, 2);

        builder.Property(sr => sr.PassengerName)
            .HasMaxLength(200);

        builder.Property(sr => sr.PassengerDocument)
            .HasMaxLength(50);

        builder.Property(sr => sr.IsConfirmed)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(sr => sr.IsCheckedIn)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(sr => sr.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // Relationships
        builder.HasOne(sr => sr.Flight)
            .WithMany(f => f.SeatReservations)
            .HasForeignKey(sr => sr.FlightId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sr => sr.Booking)
            .WithMany(b => b.SeatReservations)
            .HasForeignKey(sr => sr.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sr => sr.Seat)
            .WithMany(s => s.Reservations)
            .HasForeignKey(sr => sr.SeatId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes for efficient querying
        builder.HasIndex(sr => sr.FlightId);
        builder.HasIndex(sr => sr.BookingId);
        builder.HasIndex(sr => new { sr.SeatId, sr.FlightId })
            .IsUnique(); // Ensure a seat can only be reserved once per flight
    }
}
