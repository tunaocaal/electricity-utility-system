using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.SubscriptionLifecycle;

// Sözleşmenin ilerleyen adımları:
//   POST /subscriptions/{id}/deposit-payment  -> güvence tahsil edildi (AwaitingDeposit -> AwaitingActivation)
//   POST /subscriptions/{id}/activate         -> aktifleştir (AwaitingActivation -> Active)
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

        // ABN-02 + başlangıç endeksi: noktada takılı sayaç ve onun geçerli bir okuması olmalı.
        // Meters'a soruyoruz (Contracts); sayaç yoksa okuma da yoktur.
        var startReading = await meterReadings.FindLatestValidAtAsync(subscription.ConsumptionPointId, ct);

        if (startReading is null)
        {
            return Conflict("The consumption point needs an installed meter with a valid reading (record an initial reading).");
        }

        var point = await db.ConsumptionPoints.FirstAsync(x => x.Id == subscription.ConsumptionPointId, ct);

        subscription.Activate(startReading.MeterId, startReading.ReadingId, startReading.Value, clock.GetUtcNow());
        point.Activate();

        // Sözleşme + nokta tek transaction.
        await db.SaveChangesAsync(ct);

        return Ok(await db.SubscriptionResponses().FirstAsync(x => x.Id == id, ct));
    }
}
