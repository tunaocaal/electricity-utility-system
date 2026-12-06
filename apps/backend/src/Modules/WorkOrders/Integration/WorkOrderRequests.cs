using Kcetas.Meters.Contracts;
using Kcetas.WorkOrders.Contracts;
using Kcetas.WorkOrders.Domain;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.WorkOrders.Integration;

internal sealed class WorkOrderRequests(WorkOrdersDbContext db, IMeterInstallations installations, TimeProvider clock)
    : IWorkOrderRequests, IOpenWorkOrders
{
    public async Task<Guid?> RequestFinalReadingAsync(Guid consumptionPointId, Guid subscriptionId, Guid requestedByUserId, CancellationToken ct)
    {
        var existing = await OpenFinalReading(consumptionPointId, ct);
        if (existing is not null) return existing;

        if (await installations.FindInstalledAtAsync(consumptionPointId, ct) is null) return null;

        var workOrder = WorkOrder.Create(WorkOrderType.FinalReading, consumptionPointId, WorkOrderPriority.High, null,
            "Contract terminated: final reading (ABN-06).", null, requestedByUserId, clock.GetUtcNow(), subscriptionId);

        db.WorkOrders.Add(workOrder);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request opened it at the same time (one open work order of a type per point: unique index).
            db.ChangeTracker.Clear();
            return await OpenFinalReading(consumptionPointId, ct);
        }

        return workOrder.Id;
    }

    public Task<bool> AnyOpenAtAsync(Guid consumptionPointId, CancellationToken ct) =>
        db.WorkOrders.AnyAsync(x => x.ConsumptionPointId == consumptionPointId
            && (x.Status == WorkOrderStatus.Open || x.Status == WorkOrderStatus.Assigned || x.Status == WorkOrderStatus.InProgress), ct);

    private Task<Guid?> OpenFinalReading(Guid consumptionPointId, CancellationToken ct) =>
        db.WorkOrders
            .Where(x => x.ConsumptionPointId == consumptionPointId && x.Type == WorkOrderType.FinalReading
                        && (x.Status == WorkOrderStatus.Open || x.Status == WorkOrderStatus.Assigned || x.Status == WorkOrderStatus.InProgress))
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);
}
