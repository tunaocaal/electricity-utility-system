namespace Kcetas.Billing.Contracts;

// Açma-kesme kararları için borç durumu (iş emirleri sorar).
public interface IDebts
{
    Task<DebtStatus> GetAsync(Guid subscriptionId, CancellationToken ct);
}

// CanDisconnect (SAH-01): gecikmiş borç var + kesme uyarısı gönderilmiş + bekleme süresi (5 iş günü) dolmuş.
// Reason: neden kesilemeyeceği (CanDisconnect false ise).
public sealed record DebtStatus(
    decimal OverdueAmount,
    int OverdueInvoiceCount,
    DateTimeOffset? EarliestWarningSentAt,
    DateOnly? DisconnectionAllowedFrom,
    bool CanDisconnect,
    string? Reason);
