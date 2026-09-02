using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class SeatTypePricingConfiguration : IEntityTypeConfiguration<SeatTypePricing>
{
    public void Configure(EntityTypeBuilder<SeatTypePricing> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SeatType)
            .IsRequired();

        builder.HasIndex(s => s.SeatType)
            .IsUnique();

        builder.Property(s => s.Price)
            .HasColumnType("decimal(10,2)")
            .IsRequired();

        builder.Property(s => s.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("USD");

        builder.Property(s => s.UpdatedAt)
            .IsRequired();
    }
}
