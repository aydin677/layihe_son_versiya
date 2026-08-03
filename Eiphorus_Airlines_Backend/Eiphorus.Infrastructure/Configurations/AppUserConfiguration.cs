using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.ParticipantNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(u => u.ParticipantNumber)
            .IsUnique();

        builder.Property(u => u.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.DocumentNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.CitizenshipCountryCode)
            .IsRequired()
            .HasMaxLength(5);

        builder.Property(u => u.CreatedAt)
            .IsRequired();

        // Country ilişkisi
        builder.HasOne(u => u.Country)
            .WithMany(c => c.Users)
            .HasForeignKey(u => u.CountryId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        // Booking ilişkisi — SetNull allows user deletion while preserving checked-in bookings
        builder.HasMany(u => u.Bookings)
            .WithOne(b => b.User)
            .HasForeignKey(b => b.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        // RefreshToken ilişkisi — Cascade ile temizlenir
        builder.HasMany(u => u.RefreshTokens)
            .WithOne(r => r.User)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
