using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class AirportConfiguration : IEntityTypeConfiguration<Airport>
{
    public void Configure(EntityTypeBuilder<Airport> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Code)
            .IsRequired()
            .HasMaxLength(3);

        builder.HasIndex(a => a.Code)
            .IsUnique();

        // Multilingual Name fields
        builder.Property(a => a.NameAz)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.NameEn)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.NameRu)
            .IsRequired()
            .HasMaxLength(200);

        // Multilingual City fields
        builder.Property(a => a.CityAz)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.CityEn)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.CityRu)
            .IsRequired()
            .HasMaxLength(100);

        // Multilingual Country fields
        builder.Property(a => a.CountryAz)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.CountryEn)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.CountryRu)
            .IsRequired()
            .HasMaxLength(100);
    }
}
