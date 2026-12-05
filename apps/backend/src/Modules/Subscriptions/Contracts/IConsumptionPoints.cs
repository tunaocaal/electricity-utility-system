namespace Kcetas.Subscriptions.Contracts;

// Diğer modüllerin tüketim noktaları hakkında sorduğu soru (iş emirleri: "nokta var mı, kapalı mı?").
public interface IConsumptionPoints
{
    // Yoksa null.
    Task<ConsumptionPointInfo?> FindAsync(Guid consumptionPointId, CancellationToken ct);
}

// Dışarıya verilen özet. Durum enum'u Subscriptions'ın iç meselesi; dışarıya sadece gereken bilgi.
// OpenSubscriptionId / OpenSubscriptionStatus: noktadaki açık (feshedilmemiş) sözleşme; yoksa null.
public sealed record ConsumptionPointInfo(
    Guid Id, string UniqueCode, int DistrictId, string Address, bool IsClosed,
    Guid? OpenSubscriptionId = null, string? OpenSubscriptionStatus = null,
    // SAH-07: açık sözleşmenin abonesinin kesme koruması ("None" / "ManualApproval" / "Blocked").
    string? SubscriberProtection = null);
