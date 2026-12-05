using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.SubscriptionLifecycle;

// Next steps of a contract:
//   POST /subscriptions/{id}/deposit-payment  -> deposit collected (AwaitingDeposit -> AwaitingActivation)
//   POST /subscriptions/{id}/activate         -> activate (AwaitingActivation -> Active)
[ApiController]
[Route("subscriptions/{id:guid}")]
[Authorize]
public class SubscriptionLifecycleController(
    SubscriptionsDbContext db,
    IMeterReadings meterReadings,
    TimeProvider clock) : ControllerBase
{
    [HttpPost("deposit-payment")]
    public async Task<IActionResult> RecordDepositPayment(Guid id, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (subscription is null)
        {
            return NotFound();
        }

        if (subscription.Status != SubscriptionStatus.AwaitingDeposit)
        {
            return Conflict($"No deposit is awaited while the subscription is {subscription.Status}.");
        }

        subscription.RecordDepositPayment(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);

        return Ok(await db.SubscriptionResponses().FirstAsync(x => x.Id == id, ct));
    }

    [HttpPost("activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (subscription is null)
        {
            return NotFound();
        }

        if (subscription.Status == SubscriptionStatus.AwaitingDeposit)
        {
            return Conflict("The security deposit has not been paid yet.");
        }

        if (subscription.Status != SubscriptionStatus.AwaitingActivation)
        {
            return Conflict($"A subscription cannot be activated while it is {subscription.Status}.");
        }

        // ABN-02 + start index: the point must have an installed meter with a valid reading.
        // We ask Meters (Contracts); no meter means no reading either.
        var startReading = await meterReadings.FindLatestValidAtAsync(subscription.ConsumptionPointId, ct);

        if (startReading is null)
        {
            return Conflict("The consumption point needs an installed meter with a valid reading (record an initial reading).");
        }

        var point = await db.ConsumptionPoints.FirstAsync(x => x.Id == subscription.ConsumptionPointId, ct);

        subscription.Activate(startReading.MeterId, startReading.ReadingId, startReading.Value, clock.GetUtcNow());
        point.Activate();

        // Contract + point in one transaction.
        await db.SaveChangesAsync(ct);

        return Ok(await db.SubscriptionResponses().FirstAsync(x => x.Id == id, ct));
    }
}
