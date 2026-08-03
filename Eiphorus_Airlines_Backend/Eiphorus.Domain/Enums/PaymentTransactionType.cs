namespace Eiphorus.Domain.Enums;

/// <summary>
/// Ödeme işlemi türü.
/// Payment: Müşteriden ödeme alınması.
/// Refund: Müşteriye geri ödeme yapılması.
/// </summary>
public enum PaymentTransactionType
{
    /// <summary>Normal payment from customer to airline.</summary>
    Payment = 1,

    /// <summary>Refund from airline to customer (e.g. cancellation).</summary>
    Refund = 2
}
