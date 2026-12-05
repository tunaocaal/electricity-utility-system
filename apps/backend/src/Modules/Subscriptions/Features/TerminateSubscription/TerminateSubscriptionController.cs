using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.WorkOrders.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.TerminateSubscription;

public sealed record TerminateSubscriptionRequest([Required] DateOnly? EndDate);

// POST /subscriptions/{id}/terminate -> end the contract (also one not yet active: withdrawn).
// 409 if already ended; 400 if the end is before the start. An action that changes state, so a
// named POST rather than PUT/PATCH.
[ApiController]
[Route("subscriptions/{id:guid}/terminate")]
[Authorize]
public class TerminateSubscriptionController(SubscriptionsDbContext db, IWorkOrderRequests workOrders, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Terminate(Guid id, TerminateSubscriptionRequest request, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (subscription is null)
        {
            return NotFound();
        }

        if (subscription.Status == SubscriptionStatus.Terminated)
        {
            return Conflict("The subscription is already terminated.");
        }

        if (request.EndDate!.Value < subscription.StartDate)
        {
            ModelState.AddModelError(nameof(request.EndDate), "End date cannot be before the start date.");
            return ValidationProblem(ModelState);
        }

        var wasInUse = subscription.Terminate(request.EndDate.Value, clock.GetUtcNow());

        // If a contract in use (active/suspended) ended, the point becomes "passive". Same
        // DbContext: contract + point in ONE SaveChanges, i.e. one transaction.
        if (wasInUse)
        {
            var point = await db.ConsumptionPoints.FirstAsync(x => x.Id == subscription.ConsumptionPointId, ct);
            point.Deactivate();
        }

        await db.SaveChangesAsync(ct);

        // ABN-06: if a contract in use ended, a final reading work order is opened (when it completes, the closing
        // invoice is issued). AFTER the termination is saved, in another module: if the work order cannot be
        // opened the termination is not rolled back; the response says so.
        Guid? finalReadingWorkOrderId = null;
        if (wasInUse && User.GetUserId() is { } userId)
        {
            finalReadingWorkOrderId = await workOrders.RequestFinalReadingAsync(subscription.ConsumptionPointId, subscription.Id, userId, ct);
        }

        var response = await db.SubscriptionResponses().FirstAsync(x => x.Id == id, ct);
        return Ok(new { Subscription = response, FinalReadingWorkOrderId = finalReadingWorkOrderId });
    }
}
