using Eiphorus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eiphorus.Infrastructure.Configurations;

public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.HasKey(t => t.Id);

        // PaymentIntentId is a unique Stripe identifier — index it for
        // fast look-ups during server-side verification.
        builder.Property(t => t.PaymentIntentId)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(t => t.PaymentIntentId)
            .IsUnique();

        builder.Property(t => t.TransactionId)
            .HasMaxLength(100);

        builder.Property(t => t.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(t => t.FailureReason)
            .HasMaxLength(500);

        builder.Property(t => t.AmountCents)
            .IsRequired();

        // FK to Booking — cascade delete: payment records belong to the booking
        // and have no meaning without it. Deleting a cancelled booking removes
        // its payment history as well.
        builder.HasOne(t => t.Booking)
            .WithMany()
            .HasForeignKey(t => t.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
