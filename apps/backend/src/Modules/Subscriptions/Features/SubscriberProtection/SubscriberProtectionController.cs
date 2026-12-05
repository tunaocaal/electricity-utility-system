using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.SubscriberProtection;

public sealed record SetProtectionRequest([Required] DisconnectionProtection? Protection, [Required, MaxLength(300)] string Reason);

// PUT /subscribers/{id}/protection { protection, reason } -> SAH-07 disconnection protection (Admin, contract officer).
[ApiController]
[Route("subscribers/{id:guid}/protection")]
[Authorize(Policy = AuthPolicies.ManageSubscriberProtection)]
public class SubscriberProtectionController(SubscriptionsDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Set(Guid id, SetProtectionRequest request, CancellationToken ct)
    {
        var subscriber = await db.Subscribers.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (subscriber is null) return NotFound();

        subscriber.SetProtection(request.Protection!.Value, request.Reason, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);

        return Ok(SubscriberResponse.From(subscriber, User.CanViewPersonalData()));
    }
}
