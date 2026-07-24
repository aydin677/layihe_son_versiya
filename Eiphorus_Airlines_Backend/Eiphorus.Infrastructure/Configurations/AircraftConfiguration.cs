using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class AircraftConfiguration : IEntityTypeConfiguration<Aircraft>
{
    public void Configure(EntityTypeBuilder<Aircraft> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Model)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(a => a.Model)
            .IsUnique();

        builder.HasMany(a => a.Cabins)
            .WithOne(c => c.Aircraft)
            .HasForeignKey(c => c.AircraftId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
