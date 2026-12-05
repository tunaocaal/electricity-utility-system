using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

internal sealed class SubscriberContacts(SubscriptionsDbContext db) : ISubscriberContacts
{
    public Task<SubscriberContact?> FindAsync(Guid subscriberId, CancellationToken ct) =>
        db.Subscribers
            .Where(x => x.Id == subscriberId)
            .Select(x => new SubscriberContact(
                x.Id,
                x.Type == SubscriberType.Individual ? x.FirstName + " " + x.LastName : x.CompanyName!,
                x.Phone, x.Email, x.SmsConsent, x.EmailConsent))
            .FirstOrDefaultAsync(ct);
}
