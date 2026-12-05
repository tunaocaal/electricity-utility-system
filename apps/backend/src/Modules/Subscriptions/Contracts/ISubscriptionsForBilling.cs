namespace Kcetas.Subscriptions.Contracts;

// The question billing asks about a contract: to whom, at which point and with which tariff is the invoice issued?
public interface ISubscriptionsForBilling
{
    Task<SubscriptionBillingInfo?> FindAsync(Guid subscriptionId, CancellationToken ct);
}

// CanBeBilled: active / suspended or terminated (closing invoice) and activated at least once.
public sealed record SubscriptionBillingInfo(
    Guid SubscriptionId,
    long Number,
    bool CanBeBilled,
    string Status,
    Guid SubscriberId,
    string SubscriberName,
    // A corporate (tax-numbered) recipient gets an e-Invoice, an individual an e-Archive invoice.
    bool SubscriberIsCorporate,
    Guid ConsumptionPointId,
    string UniqueCode,
    ConsumerGroup ConsumerGroup,
    Guid? StartReadingId,
    DateOnly StartDate,
    DateOnly? EndDate);
