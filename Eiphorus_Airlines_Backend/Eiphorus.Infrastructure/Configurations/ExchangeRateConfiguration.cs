using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("ExchangeRates");
        
        builder.HasKey(e => e.Id);
        
        builder.Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);
        
        builder.Property(e => e.Rate)
            .IsRequired()
            .HasPrecision(18, 4);
        
        builder.Property(e => e.UpdatedAt)
            .IsRequired();
        
        // Unique constraint on currency code
        builder.HasIndex(e => e.CurrencyCode)
            .IsUnique();
        
        // Seed initial exchange rates
        builder.HasData(
            new ExchangeRate
            {
                Id = 1,
                CurrencyCode = "AZN",
                Rate = 1.7000m,
                UpdatedAt = DateTime.UtcNow
            },
            new ExchangeRate
            {
                Id = 2,
                CurrencyCode = "EUR",
                Rate = 0.8600m,
                UpdatedAt = DateTime.UtcNow
            }
        );
    }
}
