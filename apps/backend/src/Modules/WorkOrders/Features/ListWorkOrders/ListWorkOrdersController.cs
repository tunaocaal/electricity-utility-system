using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.WorkOrders.Domain;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.WorkOrders.Features.ListWorkOrders;

// GET /work-orders?status=Assigned&type=MeterReplacement&mine=true&consumptionPointId=...&page=1&pageSize=20
//   mine=true: the ones assigned to me (field staff's task list).
// GET /work-orders/{id}
[ApiController]
[Route("work-orders")]
[Authorize]
public class ListWorkOrdersController(WorkOrdersDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<WorkOrderPage>(200)]
    public async Task<IActionResult> List(
        [FromQuery] WorkOrderStatus? status,
        [FromQuery] WorkOrderType? type,
        [FromQuery] bool mine = false,
        [FromQuery] Guid? consumptionPointId = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.WorkOrders.AsNoTracking();

        if (status is not null) query = query.Where(x => x.Status == status);
        if (type is not null) query = query.Where(x => x.Type == type);
        if (consumptionPointId is not null) query = query.Where(x => x.ConsumptionPointId == consumptionPointId);

        if (mine)
        {
            var userId = User.GetUserId();
            query = query.Where(x => x.AssignedToUserId == userId);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            // Urgent ones first, then the newest. Priority is stored as TEXT ("Urgent", "High"...) in
            // the database, so a plain OrderBy(x => x.Priority) would sort alphabetically (High would
            // end up last); hence an explicit order that is translated to a SQL CASE.
            .OrderByDescending(x => x.Priority == WorkOrderPriority.Urgent ? 3
                                  : x.Priority == WorkOrderPriority.High ? 2
                                  : x.Priority == WorkOrderPriority.Normal ? 1 : 0)
            .ThenByDescending(x => x.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new WorkOrderPage(items.Select(WorkOrderResponse.From).ToList(), page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<WorkOrderResponse>(200)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var workOrder = await db.WorkOrders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

        return workOrder is null ? NotFound() : Ok(WorkOrderResponse.From(workOrder));
    }
}

public sealed record WorkOrderPage(IReadOnlyList<WorkOrderResponse> Items, int Page, int PageSize, int Total);
