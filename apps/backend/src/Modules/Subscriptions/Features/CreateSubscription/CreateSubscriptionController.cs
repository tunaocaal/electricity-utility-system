using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Subscriptions.Features.CreateSubscription;

public sealed record CreateSubscriptionRequest(
    [Required] Guid? SubscriberId,
    [Required] Guid? ConsumptionPointId,
    // JSON'da "2026-12-05" biçiminde.
    [Required] DateOnly? StartDate,
    [Range(0, (double)Subscription.MaxSecurityDeposit)] decimal SecurityDeposit);

// POST /subscriptions -> yeni sözleşme. Abone/nokta yoksa 400; noktada aktif sözleşme varsa 409.
[ApiController]
[Route("subscriptions")]
[Authorize]
public class CreateSubscriptionController(SubscriptionsDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateSubscriptionRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var subscriberId = request.SubscriberId!.Value;
        var pointId = request.ConsumptionPointId!.Value;

        if (!await db.Subscribers.AnyAsync(x => x.Id == subscriberId, ct))
        {
            ModelState.AddModelError(nameof(request.SubscriberId), "Subscriber not found.");
        }

        if (!await db.ConsumptionPoints.AnyAsync(x => x.Id == pointId, ct))
        {
            ModelState.AddModelError(nameof(request.ConsumptionPointId), "Consumption point not found.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (await db.Subscriptions.AnyAsync(x => x.ConsumptionPointId == pointId && x.Status == SubscriptionStatus.Active, ct))
        {
            return Conflict("This consumption point already has an active subscription. Terminate it first.");
        }

        var subscription = Subscription.Create(
            subscriberId, pointId, request.StartDate!.Value, request.SecurityDeposit, userId, clock.GetUtcNow());

        db.Subscriptions.Add(subscription);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Kontrolle kayıt arasında başka bir istek aynı noktaya sözleşme açtıysa kısmi unique index yakalar.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This consumption point already has an active subscription. Terminate it first.");
        }

        var response = await db.SubscriptionResponses().FirstAsync(x => x.Id == subscription.Id, ct);

        return Created($"/subscriptions/{subscription.Id}", response);
    }
}
