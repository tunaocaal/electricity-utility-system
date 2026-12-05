using Kcetas.Subscriptions.Contracts;
using System.ComponentModel.DataAnnotations;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.ListConsumptionPoints;

// GET /consumption-points?districtId=3807&consumerGroup=Residential&status=Active&uniqueCode=...&page=1&pageSize=20
[ApiController]
[Route("consumption-points")]
[Authorize]
public class ListConsumptionPointsController(SubscriptionsDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<ConsumptionPointPage>(200)]
    public async Task<IActionResult> List(
        [FromQuery] int? districtId,
        [FromQuery] ConsumerGroup? consumerGroup,
        [FromQuery] ConsumptionPointStatus? status,
        [FromQuery, MaxLength(ConsumptionPoint.UniqueCodeMaxLength)] string? uniqueCode,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.ConsumptionPoints.AsNoTracking();

        if (districtId is not null)
        {
            query = query.Where(x => x.DistrictId == districtId);
        }

        if (consumerGroup is not null)
        {
            query = query.Where(x => x.ConsumerGroup == consumerGroup);
        }

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(uniqueCode))
        {
            var code = uniqueCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.UniqueCode == code);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new ConsumptionPointPage(items.Select(ConsumptionPointResponse.From).ToList(), page, pageSize, total));
    }
}

public sealed record ConsumptionPointPage(IReadOnlyList<ConsumptionPointResponse> Items, int Page, int PageSize, int Total);
