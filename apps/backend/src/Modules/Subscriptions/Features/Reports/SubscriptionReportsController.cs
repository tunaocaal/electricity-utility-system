using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.Reports;

// Report 11.2-1: numbers of active subscribers and consumption points. GET
// /reports/subscriptions
[ApiController]
[Route("reports/subscriptions")]
[Authorize(Policy = AuthPolicies.ViewReports)]
public class SubscriptionReportsController(SubscriptionsDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        // GroupBy -> SQL GROUP BY: counting happens in the database, rows are not moved to the application.
        var points = await db.ConsumptionPoints.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var pointsByGroup = await db.ConsumptionPoints.GroupBy(x => x.ConsumerGroup)
            .Select(g => new { ConsumerGroup = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var subscriptions = await db.Subscriptions.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var subscribers = await db.Subscribers.GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        // "Active subscriber": a subscriber with at least one active contract.
        var activeSubscribers = await db.Subscriptions
            .Where(x => x.Status == Domain.SubscriptionStatus.Active)
            .Select(x => x.SubscriberId).Distinct().CountAsync(ct);

        return Ok(new { ActiveSubscribers = activeSubscribers, Subscribers = subscribers, Subscriptions = subscriptions, ConsumptionPoints = points, PointsByConsumerGroup = pointsByGroup });
    }
}
