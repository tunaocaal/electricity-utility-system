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
                x.Status == ConsumptionPointStatus.Closed))
            .FirstOrDefaultAsync(ct);
    }
}
