using System.ComponentModel.DataAnnotations;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.ListSubscriptions;

// GET /subscriptions?subscriberId=...&consumptionPointId=...&status=Active&page=1&pageSize=20
// All contracts of a subscriber or the contract history of a point come from here.
[ApiController]
[Route("subscriptions")]
[Authorize]
public class ListSubscriptionsController(SubscriptionsDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<SubscriptionPage>(200)]
    public async Task<IActionResult> List(
        [FromQuery] Guid? subscriberId,
        [FromQuery] Guid? consumptionPointId,
        [FromQuery] SubscriptionStatus? status,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.SubscriptionResponses();

        if (subscriberId is not null)
        {
            query = query.Where(x => x.SubscriberId == subscriberId);
        }

        if (consumptionPointId is not null)
        {
            query = query.Where(x => x.ConsumptionPointId == consumptionPointId);
        }

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new SubscriptionPage(items, page, pageSize, total));
    }
}

public sealed record SubscriptionPage(IReadOnlyList<SubscriptionResponse> Items, int Page, int PageSize, int Total);
