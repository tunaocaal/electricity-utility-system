namespace Kcetas.Billing.Domain;

public enum ServiceChargeType
{
    ReconnectionFee   // disconnection-reconnection fee (SAH-06)
}

// A non-consumption charge: added to the next invoice as a separate line.
public sealed class ServiceCharge
{
    public Guid Id { get; private set; }
    public Guid SubscriptionId { get; private set; }
    public ServiceChargeType Type { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Amount { get; private set; }

    // The work order that caused the charge: one work order cannot produce two charges (unique, idempotency).
    public Guid SourceWorkOrderId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // The invoice it was added to; cleared again if that invoice is cancelled.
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
