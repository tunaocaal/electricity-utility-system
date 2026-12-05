using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.GetSubscriber;

// GET /subscribers/{id} -> a single subscriber; 404 if not found.
[ApiController]
[Route("subscribers")]
[Authorize]
public class GetSubscriberController(SubscriptionsDbContext db) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType<SubscriberResponse>(200)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var subscriber = await db.Subscribers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

        return subscriber is null ? NotFound() : Ok(SubscriberResponse.From(subscriber, User.CanViewPersonalData()));
    }
}
