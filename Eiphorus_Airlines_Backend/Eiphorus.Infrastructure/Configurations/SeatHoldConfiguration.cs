using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class SeatHoldConfiguration : IEntityTypeConfiguration<SeatHold>
{
    public void Configure(EntityTypeBuilder<SeatHold> builder)
    {
        builder.HasKey(h => h.Id);

        builder.Property(h => h.SeatCode)
               .IsRequired()
               .HasMaxLength(10);

        builder.Property(h => h.UserId)
               .IsRequired()
               .HasMaxLength(450);

        builder.Property(h => h.ConnectionId)
               .IsRequired()
               .HasMaxLength(128);

        // Restrict cascade on Seat → SeatHold to avoid multiple cascade paths
        builder.HasOne(h => h.Seat)
               .WithMany()
               .HasForeignKey(h => h.SeatId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.Flight)
               .WithMany()
               .HasForeignKey(h => h.FlightId)
               .OnDelete(DeleteBehavior.Restrict);

        // Index for fast expiry cleanup queries
        builder.HasIndex(h => new { h.FlightId, h.ExpiresAtUtc });
        builder.HasIndex(h => h.ConnectionId);
    }
}
