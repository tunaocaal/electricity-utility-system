namespace Kcetas.Billing.Contracts;

// Invoice summary (objections: "does this invoice belong to this subscriber?").
public interface IInvoiceLookup
{
    Task<InvoiceSummary?> FindAsync(Guid invoiceId, CancellationToken ct);
}

// Status: "Calculated" / "Approved" / "Cancelled" (the name of Billing's internal enum).
public sealed record InvoiceSummary(Guid Id, string Number, Guid SubscriptionId, Guid SubscriberId, string Status);
