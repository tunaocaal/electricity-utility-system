namespace Kcetas.Billing.Domain;

public enum ServiceChargeType
{
    ReconnectionFee   // kesme-bağlama bedeli (SAH-06)
}

// Tüketim dışı bir bedel: bir sonraki faturaya ayrı kalem olarak eklenir.
public sealed class ServiceCharge
{
    public Guid Id { get; private set; }
    public Guid SubscriptionId { get; private set; }
    public ServiceChargeType Type { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Amount { get; private set; }

    // Bedeli doğuran iş emri: aynı iş emrinden iki bedel çıkmasın (unique, idempotency).
    public Guid SourceWorkOrderId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // Faturaya eklendiyse o fatura; fatura iptal edilirse yeniden boşalır.
    public Guid? BilledInvoiceId { get; private set; }

    private ServiceCharge() { }

    public static ServiceCharge Create(Guid subscriptionId, ServiceChargeType type, string description, decimal amount, Guid sourceWorkOrderId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        return new ServiceCharge
        {
            Id = Guid.CreateVersion7(),
            SubscriptionId = subscriptionId,
            Type = type,
            Description = description,
            Amount = amount,
            SourceWorkOrderId = sourceWorkOrderId,
            CreatedAt = now
        };
    }

    public void MarkBilled(Guid invoiceId) => BilledInvoiceId = invoiceId;

    public void Unbill(Guid invoiceId)
    {
        if (BilledInvoiceId == invoiceId) BilledInvoiceId = null;
    }
}
