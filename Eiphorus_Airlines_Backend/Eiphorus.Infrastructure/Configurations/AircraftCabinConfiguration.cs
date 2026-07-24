using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class AircraftCabinConfiguration : IEntityTypeConfiguration<AircraftCabin>
{
    public void Configure(EntityTypeBuilder<AircraftCabin> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Layout)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.SeatLettersJson)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.WindowSeatsJson)
            .HasMaxLength(50);

        builder.Property(c => c.AisleSeatsJson)
            .HasMaxLength(50);

        builder.Property(c => c.MiddleSeatsJson)
            .HasMaxLength(50);

        // Aynı uçakta aynı kabin sınıfı bir kez olabilir
        builder.HasIndex(c => new { c.AircraftId, c.CabinClass })
            .IsUnique();
    }
}
