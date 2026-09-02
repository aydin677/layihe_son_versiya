using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.BookingReference)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(b => b.BookingReference)
            .IsUnique();

        builder.Property(b => b.SelectedSeat)
            .HasMaxLength(100);

        builder.Property(b => b.TicketPrice)
            .HasPrecision(10, 2);

        builder.Property(b => b.SeatExtraTotal)
            .HasPrecision(10, 2)
            .HasDefaultValue(0m);

        builder.Property(b => b.ExtrasTotal)
            .HasPrecision(10, 2);

        builder.Property(b => b.GrandTotal)
            .HasPrecision(10, 2);

        builder.Property(b => b.ExchangeRateAZN)
            .HasPrecision(18, 4);

        builder.Property(b => b.ExchangeRateEUR)
            .HasPrecision(18, 4);

        builder.HasOne(b => b.Flight)
            .WithMany(f => f.Bookings)
            .HasForeignKey(b => b.FlightId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        builder.HasMany(b => b.Extras)
            .WithOne(be => be.Booking)
            .HasForeignKey(be => be.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
