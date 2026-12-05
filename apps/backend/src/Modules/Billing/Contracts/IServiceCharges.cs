namespace Kcetas.Billing.Contracts;

// Saha işlemlerinden doğan bedeller (iş emirleri bildirir).
public interface IServiceCharges
{
    // Kesme-bağlama bedeli (SAH-06): bir sonraki faturaya eklenir. Aynı iş emri için tekrar çağrılabilir (idempotent).
    Task AddReconnectionFeeAsync(Guid subscriptionId, Guid workOrderId, CancellationToken ct);
}
