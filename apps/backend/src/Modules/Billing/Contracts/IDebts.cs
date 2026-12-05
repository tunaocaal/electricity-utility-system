namespace Kcetas.Billing.Contracts;

// Debt status for disconnection/reconnection decisions (work orders ask).
public interface IDebts
{
    Task<DebtStatus> GetAsync(Guid subscriptionId, CancellationToken ct);

    // Is there an unpaid approved invoice at the point (from any contract)? (4.1.3: when closing a point)
    Task<bool> HasUnpaidAtPointAsync(Guid consumptionPointId, CancellationToken ct);
}

// CanDisconnect (SAH-01): overdue debt + disconnection warning sent + waiting period (5 business days)
// passed. Reason: why it cannot be disconnected (when CanDisconnect is false).
public sealed record DebtStatus(
    decimal OverdueAmount,
    int OverdueInvoiceCount,
    DateTimeOffset? EarliestWarningSentAt,
    DateOnly? DisconnectionAllowedFrom,
    bool CanDisconnect,
    string? Reason);
