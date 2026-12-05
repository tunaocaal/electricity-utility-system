namespace Kcetas.Subscriptions.Contracts;

// Bildirim göndermek için abonenin iletişim bilgisi ve izinleri.
public interface ISubscriberContacts
{
    Task<SubscriberContact?> FindAsync(Guid subscriberId, CancellationToken ct);
}

public sealed record SubscriberContact(Guid SubscriberId, string DisplayName, string? Phone, string? Email, bool SmsConsent, bool EmailConsent);
