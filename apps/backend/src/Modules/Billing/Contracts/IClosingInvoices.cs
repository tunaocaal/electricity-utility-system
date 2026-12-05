namespace Kcetas.Billing.Contracts;

// ABN-06: closing invoice once the final reading after termination is taken (work orders report it).
public interface IClosingInvoices
{
    // until: the moment of the final reading (inclusive). No invoice is created if one is already waiting for approval or there is no new reading (Created=false).
    Task<ClosingInvoiceResult> CreateAsync(Guid subscriptionId, DateTimeOffset until, Guid userId, CancellationToken ct);
}

public sealed record ClosingInvoiceResult(bool Created, Guid? InvoiceId, string? Reason);
