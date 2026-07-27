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

        // A320 Economy 1A and A320 Business 1A are different seats on the same flight.
        // The unique constraint must include CabinClass so both can coexist.
        builder.HasIndex(s => new { s.FlightId, s.CabinClass, s.Row, s.Letter })
            .IsUnique()
            .HasDatabaseName("IX_Seats_FlightId_CabinClass_Row_Letter");

        builder.HasOne(s => s.Flight)
            .WithMany(f => f.Seats)
            .HasForeignKey(s => s.FlightId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
