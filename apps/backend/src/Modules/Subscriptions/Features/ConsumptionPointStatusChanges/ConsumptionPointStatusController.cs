using Kcetas.Billing.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.WorkOrders.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.ConsumptionPointStatusChanges;

// Manually changed states of a consumption point:
//   POST /consumption-points/{id}/approve-connection  -> PendingConnection -> Connectable
//   POST /consumption-points/{id}/close               -> close (not with an active contract)
// Active / Passive transitions come automatically from the contract flow, not here.
[ApiController]
[Route("consumption-points/{id:guid}")]
[Authorize]
public class ConsumptionPointStatusController(SubscriptionsDbContext db, IOpenWorkOrders workOrders, IDebts debts, TimeProvider clock) : ControllerBase
{
    [HttpPost("approve-connection")]
    public Task<IActionResult> ApproveConnection(Guid id, CancellationToken ct) =>
        Change(id, ConsumptionPointStatus.PendingConnection, p => p.ApproveConnection(clock.GetUtcNow()), ct);

    [HttpPost("close")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        // Requirement 4.1.3: closing checks for an open contract.
        if (await db.Subscriptions.AnyAsync(x => x.ConsumptionPointId == id && x.Status != SubscriptionStatus.Terminated, ct))
        {
            return Conflict("The consumption point has an open subscription. Terminate it first.");
        }

        // 4.1.3: open work orders and unpaid (closing) invoices are checked too (questions to WorkOrders and Billing).
        if (await workOrders.AnyOpenAtAsync(id, ct))
        {
            return Conflict("The consumption point has an open work order.");
        }

        if (await debts.HasUnpaidAtPointAsync(id, ct))
        {
            return Conflict("The consumption point has an unpaid invoice.");
        }

        return await Change(id, null, p => p.Close(), ct);
    }

    private async Task<IActionResult> Change(Guid id, ConsumptionPointStatus? expected, Action<ConsumptionPoint> change, CancellationToken ct)
    {
        var point = await db.ConsumptionPoints.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (point is null)
        {
            return NotFound();
        }

        try
        {
            change(point);
        }
        // The state machine did not allow the transition (e.g. approving a closed point): 409.
        catch (InvalidOperationException e)
        {
            return Conflict(e.Message);
        }

        await db.SaveChangesAsync(ct);

        return Ok(ConsumptionPointResponse.From(point));
    }
}
