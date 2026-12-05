using System.ComponentModel.DataAnnotations;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.TerminateSubscription;

public sealed record TerminateSubscriptionRequest([Required] DateOnly? EndDate);

// POST /subscriptions/{id}/terminate -> sözleşmeyi bitir. Zaten bitmişse 409; bitiş başlangıçtan önceyse 400.
// "Durum değiştiren bir eylem" olduğu için PUT/PATCH değil, adı konmuş bir POST.
[ApiController]
[Route("subscriptions/{id:guid}/terminate")]
[Authorize]
public class TerminateSubscriptionController(SubscriptionsDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Terminate(Guid id, TerminateSubscriptionRequest request, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (subscription is null)
        {
            return NotFound();
        }

        if (subscription.Status != SubscriptionStatus.Active)
        {
            return Conflict("Only an active subscription can be terminated.");
        }

        if (request.EndDate!.Value < subscription.StartDate)
        {
            ModelState.AddModelError(nameof(request.EndDate), "End date cannot be before the start date.");
            return ValidationProblem(ModelState);
        }

        subscription.Terminate(request.EndDate.Value, clock.GetUtcNow());

        // Nokta "pasif"e düşer (yeni sözleşme bekler). Sözleşmeyle aynı transaction'da.
        var point = await db.ConsumptionPoints.FirstAsync(x => x.Id == subscription.ConsumptionPointId, ct);
        point.Deactivate();

        await db.SaveChangesAsync(ct);

        return Ok(await db.SubscriptionResponses().FirstAsync(x => x.Id == id, ct));
    }
}
