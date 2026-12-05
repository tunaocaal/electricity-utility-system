using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.GetConsumptionPoint;

// GET /consumption-points/{id} -> a single consumption point; 404 if not found.
[ApiController]
[Route("consumption-points")]
[Authorize]
public class GetConsumptionPointController(SubscriptionsDbContext db) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ConsumptionPointResponse>(200)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var point = await db.ConsumptionPoints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

        return point is null ? NotFound() : Ok(ConsumptionPointResponse.From(point));
    }
}
