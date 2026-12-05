using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.Reports;

// Rapor 11.2-1: aktif abone ve tüketim noktası sayıları.
// GET /reports/subscriptions
[ApiController]
[Route("reports/subscriptions")]
[Authorize(Policy = AuthPolicies.ViewReports)]
public class SubscriptionReportsController(SubscriptionsDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        // GroupBy -> SQL GROUP BY: sayım veritabanında yapılır, satırlar uygulamaya taşınmaz.
        var points = await db.ConsumptionPoints.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var pointsByGroup = await db.ConsumptionPoints.GroupBy(x => x.ConsumerGroup)
            .Select(g => new { ConsumerGroup = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var subscriptions = await db.Subscriptions.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var subscribers = await db.Subscribers.GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        // "Aktif abone": en az bir aktif sözleşmesi olan abone.
        var activeSubscribers = await db.Subscriptions
            .Where(x => x.Status == Domain.SubscriptionStatus.Active)
            .Select(x => x.SubscriberId).Distinct().CountAsync(ct);

        return Ok(new { ActiveSubscribers = activeSubscribers, Subscribers = subscribers, Subscriptions = subscriptions, ConsumptionPoints = points, PointsByConsumerGroup = pointsByGroup });
    }
}
