namespace Kcetas.Billing.Contracts;

// ABN-06: fesih sonrası son okuma alınınca kapanış faturası (iş emirleri bildirir).
public interface IClosingInvoices
{
    // until: son okumanın anı (dahil). Zaten onay bekleyen fatura varsa / yeni okuma yoksa fatura oluşmaz (Created=false).
    Task<ClosingInvoiceResult> CreateAsync(Guid subscriptionId, DateTimeOffset until, Guid userId, CancellationToken ct);
}

public sealed record ClosingInvoiceResult(bool Created, Guid? InvoiceId, string? Reason);
