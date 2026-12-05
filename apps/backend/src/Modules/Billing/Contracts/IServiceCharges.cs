namespace Kcetas.Billing.Contracts;

// Charges arising from field operations (work orders report them).
public interface IServiceCharges
{
    // Disconnection-reconnection fee (SAH-06): added to the next invoice. Can be called again for the same work order (idempotent).
    Task AddReconnectionFeeAsync(Guid subscriptionId, Guid workOrderId, CancellationToken ct);
}
