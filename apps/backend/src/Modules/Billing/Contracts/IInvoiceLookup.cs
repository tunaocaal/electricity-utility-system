namespace Kcetas.Billing.Contracts;

// Fatura özeti (itiraz kaydı: "bu fatura bu aboneye mi ait?").
public interface IInvoiceLookup
{
    Task<InvoiceSummary?> FindAsync(Guid invoiceId, CancellationToken ct);
}

// Status: "Calculated" / "Approved" / "Cancelled" (Billing'in iç enum'unun adı).
public sealed record InvoiceSummary(Guid Id, string Number, Guid SubscriptionId, Guid SubscriberId, string Status);
