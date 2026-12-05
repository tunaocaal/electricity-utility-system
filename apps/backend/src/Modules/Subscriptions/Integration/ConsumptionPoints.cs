using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

internal sealed class ConsumptionPoints(SubscriptionsDbContext db) : IConsumptionPoints
{
    public Task<ConsumptionPointInfo?> FindAsync(Guid consumptionPointId, CancellationToken ct)
    {
        return db.ConsumptionPoints
            .Where(x => x.Id == consumptionPointId)
            .Select(x => new ConsumptionPointInfo(
                x.Id, x.UniqueCode, x.DistrictId, x.Neighborhood + ", " + x.AddressLine,
                x.Status == ConsumptionPointStatus.Closed,
                db.Subscriptions.Where(s => s.ConsumptionPointId == x.Id && s.Status != SubscriptionStatus.Terminated).Select(s => (Guid?)s.Id).FirstOrDefault(),
                db.Subscriptions.Where(s => s.ConsumptionPointId == x.Id && s.Status != SubscriptionStatus.Terminated).Select(s => s.Status.ToString()).FirstOrDefault(),
                (from s in db.Subscriptions
                 join b in db.Subscribers on s.SubscriberId equals b.Id
                 where s.ConsumptionPointId == x.Id && s.Status != SubscriptionStatus.Terminated
                 select b.Protection.ToString()).FirstOrDefault()))
            .FirstOrDefaultAsync(ct);
    }
}
