namespace Kcetas.Subscriptions.Contracts;

// Faturalamanın sözleşme hakkında sorduğu soru: kime, hangi noktada, hangi tarifeyle fatura kesilecek?
public interface ISubscriptionsForBilling
{
    Task<SubscriptionBillingInfo?> FindAsync(Guid subscriptionId, CancellationToken ct);
}

// CanBeBilled: aktif / askıda ya da feshedilmiş (kapanış faturası) ve en az bir kez aktifleşmiş.
public sealed record SubscriptionBillingInfo(
    Guid SubscriptionId,
    long Number,
    bool CanBeBilled,
    string Status,
    Guid SubscriberId,
    string SubscriberName,
    // Kurumsal (VKN'li) alıcıya e-Fatura, bireysele e-Arşiv kesilir.
    bool SubscriberIsCorporate,
    Guid ConsumptionPointId,
    string UniqueCode,
    ConsumerGroup ConsumerGroup,
    Guid? StartReadingId,
    DateOnly StartDate,
    DateOnly? EndDate);
