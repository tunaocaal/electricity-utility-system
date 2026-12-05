using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

internal sealed class SubscriptionPower(SubscriptionsDbContext db, TimeProvider clock) : ISubscriptionPower
{
    public async Task SuspendAsync(Guid subscriptionId, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstAsync(x => x.Id == subscriptionId, ct);
        subscription.Suspend(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    public async Task ResumeAsync(Guid subscriptionId, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstAsync(x => x.Id == subscriptionId, ct);
        subscription.Resume();
        await db.SaveChangesAsync(ct);
    }
}
