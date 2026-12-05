using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.GetSubscription;

// GET /subscriptions/{id} -> a single contract (with the subscriber name and address); 404 if not found.
[ApiController]
[Route("subscriptions")]
[Authorize]
public class GetSubscriptionController(SubscriptionsDbContext db) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType<SubscriptionResponse>(200)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var subscription = await db.SubscriptionResponses().FirstOrDefaultAsync(x => x.Id == id, ct);

        return subscription is null ? NotFound() : Ok(subscription);
    }
}
