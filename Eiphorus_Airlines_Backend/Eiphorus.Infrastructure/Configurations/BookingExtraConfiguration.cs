using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class BookingExtraConfiguration : IEntityTypeConfiguration<BookingExtra>
{
    public void Configure(EntityTypeBuilder<BookingExtra> builder)
    {
        builder.HasKey(be => be.Id);

        builder.Property(be => be.PassengerIndex)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(be => be.Quantity)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(be => be.PriceSnapshot)
            .HasPrecision(10, 2);

        builder.HasOne(be => be.ExtraOption)
            .WithMany(e => e.BookingExtras)
            .HasForeignKey(be => be.ExtraOptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
