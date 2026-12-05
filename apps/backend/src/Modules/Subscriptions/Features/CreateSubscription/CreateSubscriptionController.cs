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

// POST /subscriptions -> yeni sözleşme ("güvence bekliyor" ya da "aktivasyon bekliyor" durumunda).
// Abone/nokta yoksa 400; noktada açık sözleşme varsa ya da nokta sözleşmeye uygun değilse 409.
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

        // Gereksinim 3.1: sözleşme için nokta "bağlanabilir" (ya da önceki sözleşmesi bitmiş, pasif) olmalı.
        if (!point!.CanStartSubscription)
        {
            return Conflict($"A subscription cannot be started while the consumption point is {point.Status}.");
        }

        // ABN-07: sözleşme, noktanın bağlantı onayından önceki bir tarihte başlayamaz.
        if (point.ConnectionApprovedAt is { } approvedAt && request.StartDate!.Value < DateOnly.FromDateTime(approvedAt.UtcDateTime))
        {
            ModelState.AddModelError(nameof(request.StartDate),
                $"Start date cannot be before the consumption point's connection approval ({DateOnly.FromDateTime(approvedAt.UtcDateTime):yyyy-MM-dd}).");
            return ValidationProblem(ModelState);
        }

        var subscription = Subscription.Create(
            subscriberId, pointId, request.StartDate!.Value, request.SecurityDeposit, userId, clock.GetUtcNow());

        // Sözleşme bekleyen durumda başlar (güvence / aktivasyon); nokta ancak aktivasyonda "Active" olur.
        db.Subscriptions.Add(subscription);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Kontrolle kayıt arasında başka bir istek aynı noktaya sözleşme açtıysa kısmi unique index yakalar.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This consumption point already has an open subscription. Terminate it first.");
        }

        var response = await db.SubscriptionResponses().FirstAsync(x => x.Id == subscription.Id, ct);

        return Created($"/subscriptions/{subscription.Id}", response);
    }
}
