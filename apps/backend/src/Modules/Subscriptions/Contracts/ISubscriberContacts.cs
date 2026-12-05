namespace Kcetas.Subscriptions.Contracts;

// The subscriber's contact details and consents, for sending notifications.
public interface ISubscriberContacts
{
    Task<SubscriberContact?> FindAsync(Guid subscriberId, CancellationToken ct);
}

public sealed record SubscriberContact(Guid SubscriberId, string DisplayName, string? Phone, string? Email, bool SmsConsent, bool EmailConsent);
