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
    // In JSON as "2026-12-05".
    [Required] DateOnly? StartDate,
    [Range(0, (double)Subscription.MaxSecurityDeposit)] decimal SecurityDeposit);

// POST /subscriptions -> a new contract (in "waiting for deposit" or "waiting for activation").
// 400 if the subscriber/point does not exist; 409 if the point has an open contract or is not
// eligible for a contract.
[ApiController]
[Route("subscriptions")]
[Authorize]
public class CreateSubscriptionController(SubscriptionsDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SubscriptionResponse>(201)]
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

        var point = await db.ConsumptionPoints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pointId, ct);

        if (point is null)
        {
            ModelState.AddModelError(nameof(request.ConsumptionPointId), "Consumption point not found.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (await db.Subscriptions.AnyAsync(x => x.ConsumptionPointId == pointId && x.Status != SubscriptionStatus.Terminated, ct))
        {
            return Conflict("This consumption point already has an open subscription. Terminate it first.");
        }

        // Requirement 3.1: for a contract the point must be "connectable" (or passive, its previous contract ended).
        if (!point!.CanStartSubscription)
        {
            return Conflict($"A subscription cannot be started while the consumption point is {point.Status}.");
        }

        // ABN-07: a contract cannot start before the point's connection approval date.
        if (point.ConnectionApprovedAt is { } approvedAt && request.StartDate!.Value < DateOnly.FromDateTime(approvedAt.UtcDateTime))
        {
            ModelState.AddModelError(nameof(request.StartDate),
                $"Start date cannot be before the consumption point's connection approval ({DateOnly.FromDateTime(approvedAt.UtcDateTime):yyyy-MM-dd}).");
            return ValidationProblem(ModelState);
        }

        var subscription = Subscription.Create(
            subscriberId, pointId, request.StartDate!.Value, request.SecurityDeposit, userId, clock.GetUtcNow());

        // The contract starts in a waiting state (deposit / activation); the point only becomes "Active" on activation.
        db.Subscriptions.Add(subscription);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // If another request opened a contract at the same point between the check and the save, the partial unique index catches it.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This consumption point already has an open subscription. Terminate it first.");
        }

        var response = await db.SubscriptionResponses().FirstAsync(x => x.Id == subscription.Id, ct);

        return Created($"/subscriptions/{subscription.Id}", response);
    }
}
