using System.ComponentModel.DataAnnotations;
using Kcetas.Notifications.Contracts;
using Kcetas.Notifications.Domain;
using Kcetas.Notifications.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Notifications.Features;

public sealed record NotificationResponse(
    Guid Id, Guid SubscriberId, NotificationKind Kind, NotificationChannel Channel, Guid RelatedId,
    string MaskedRecipient, string Message, string DeliveryResult, DateTimeOffset SentAt);

// GET /notifications?subscriberId=&kind=&relatedId= -> delivery log (recipient masked).
[ApiController]
[Route("notifications")]
[Authorize]
public class NotificationsController(NotificationsDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? subscriberId,
        [FromQuery] NotificationKind? kind,
        [FromQuery] Guid? relatedId,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Notifications.AsNoTracking();

        if (subscriberId is not null) query = query.Where(x => x.SubscriberId == subscriberId);
        if (kind is not null) query = query.Where(x => x.Kind == kind);
        if (relatedId is not null) query = query.Where(x => x.RelatedId == relatedId);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.SentAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new NotificationResponse(x.Id, x.SubscriberId, x.Kind, x.Channel, x.RelatedId, x.MaskedRecipient, x.Message, x.DeliveryResult, x.SentAt))
            .ToListAsync(ct);

        return Ok(new { Items = items, Page = page, PageSize = pageSize, Total = total });
    }
}
