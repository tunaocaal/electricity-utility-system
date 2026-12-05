using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

internal sealed class SubscriptionsForBilling(SubscriptionsDbContext db) : ISubscriptionsForBilling
{
    public Task<SubscriptionBillingInfo?> FindAsync(Guid subscriptionId, CancellationToken ct)
    {
        return (
            from s in db.Subscriptions
            join sub in db.Subscribers on s.SubscriberId equals sub.Id
            join p in db.ConsumptionPoints on s.ConsumptionPointId equals p.Id
            where s.Id == subscriptionId
            select new SubscriptionBillingInfo(
                s.Id,
                s.Number,
                // A contract that was never activated (still waiting) has no invoices.
                s.ActivatedAt != null && (s.Status == SubscriptionStatus.Active
                                          || s.Status == SubscriptionStatus.Suspended
                                          || s.Status == SubscriptionStatus.Terminated),
                s.Status.ToString(),
                sub.Id,
                sub.Type == SubscriberType.Individual ? sub.FirstName + " " + sub.LastName : sub.CompanyName!,
                sub.Type == SubscriberType.Corporate,
                p.Id,
                p.UniqueCode,
                p.ConsumerGroup,
                s.StartReadingId,
                s.StartDate,
                s.EndDate))
            .FirstOrDefaultAsync(ct);
    }
}
