namespace Kcetas.Billing.Domain;

public enum PaymentChannel
{
    Bank,     // banka / otomatik ödeme
    Online,   // internet / mobil
    Cash      // vezne
}

// Tahsilat (gereksinim 9.3 "tahsilatlar"): bir faturaya yapılan ödeme. Kısmi ödeme olabilir.
public sealed class Payment
{
    public const int ReferenceMaxLength = 100;

    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentChannel Channel { get; private set; }

    // Banka / ödeme sistemi işlem numarası: aynı işlem iki kez kaydedilmesin (unique).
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
