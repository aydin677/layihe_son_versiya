using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Letter)
            .IsRequired()
            .HasMaxLength(1);

        builder.Property(s => s.ExtraPrice)
            .HasPrecision(10, 2);

        // SeatCode computed column değil, property — index için
        builder.Ignore(s => s.SeatCode);

        // Aynı uçuşta aynı koltuk kodu bir kez olabilir
        builder.HasIndex(s => new { s.FlightId, s.Row, s.Letter })
            .IsUnique();

        builder.HasOne(s => s.Flight)
            .WithMany(f => f.Seats)
            .HasForeignKey(s => s.FlightId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
