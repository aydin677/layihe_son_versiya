using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class PassengerConfiguration : IEntityTypeConfiguration<Passenger>
{
    public void Configure(EntityTypeBuilder<Passenger> builder)
    {
        builder.ToTable("Passengers");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Gender)
            .HasMaxLength(20);

        builder.Property(p => p.Nationality)
            .HasMaxLength(100);

        builder.Property(p => p.DocumentType)
            .HasMaxLength(50);

        builder.Property(p => p.DocumentSubtype)
            .HasMaxLength(50);

        builder.Property(p => p.FinCode)
            .HasMaxLength(50);

        builder.Property(p => p.SerialNumber)
            .HasMaxLength(50);

        builder.Property(p => p.DocumentNumber)
            .HasMaxLength(100);

        builder.Property(p => p.PhoneCountryCode)
            .HasMaxLength(10);

        builder.Property(p => p.PhonePrefix)
            .HasMaxLength(10);

        builder.Property(p => p.PhoneNumber)
            .HasMaxLength(50);

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        // Relationships
        builder.HasOne(p => p.Booking)
            .WithMany(b => b.Passengers)
            .HasForeignKey(p => p.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for efficient passenger lookup by booking
        builder.HasIndex(p => p.BookingId);
        builder.HasIndex(p => new { p.BookingId, p.PassengerIndex });
    }
}
