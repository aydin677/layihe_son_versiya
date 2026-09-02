using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class UserHiddenBookingConfiguration : IEntityTypeConfiguration<UserHiddenBooking>
{
    public void Configure(EntityTypeBuilder<UserHiddenBooking> builder)
    {
        builder.ToTable("UserHiddenBookings");
        
        builder.HasKey(h => h.Id);

        builder.Property(h => h.UserId)
            .IsRequired()
            .HasMaxLength(450); // Standard ASP.NET Identity user ID length

        builder.Property(h => h.HiddenAt)
            .IsRequired();

        // Relationships
        builder.HasOne(h => h.User)
            .WithMany()
            .HasForeignKey(h => h.UserId)
            .OnDelete(DeleteBehavior.Cascade); // If user is deleted, remove their hidden records

        builder.HasOne(h => h.Booking)
            .WithMany()
            .HasForeignKey(h => h.BookingId)
            .OnDelete(DeleteBehavior.Cascade); // If booking is deleted, remove hidden records

        // Unique constraint: one user can only hide a booking once
        builder.HasIndex(h => new { h.UserId, h.BookingId })
            .IsUnique();
    }
}
