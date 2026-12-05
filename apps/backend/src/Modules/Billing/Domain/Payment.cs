namespace Kcetas.Billing.Domain;

public enum PaymentChannel
{
    Bank,     // bank / direct debit
    Online,   // online / mobile
    Cash      // vezne
}

// Payment (requirement 9.3 "collections"): a payment against an invoice. Can be partial.
public sealed class Payment
{
    public const int ReferenceMaxLength = 100;

    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentChannel Channel { get; private set; }

    // Transaction number of the bank / payment system: the same transaction must not be recorded twice (unique).
    public string Reference { get; private set; } = "";

    public DateTimeOffset PaidAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }

    private Payment() { }

    internal static Payment Create(Guid invoiceId, decimal amount, PaymentChannel channel, string reference,
        DateTimeOffset paidAt, Guid? userId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        reference = reference.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reference.Length, ReferenceMaxLength, nameof(reference));
        if (!Enum.IsDefined(channel)) throw new ArgumentOutOfRangeException(nameof(channel));

        return new Payment
        {
            Id = Guid.CreateVersion7(),
            InvoiceId = invoiceId,
            Amount = amount,
            Channel = channel,
            Reference = reference,
            PaidAt = paidAt,
            CreatedAt = now,
            CreatedByUserId = userId
        };
    }
}
