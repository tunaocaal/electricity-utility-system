using Kcetas.Documents.Contracts;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.WorkOrders.Integration;

// Belge yüklenirken sahibin varlık kontrolü (Documents modülü bu modülü tanımaz).
internal sealed class WorkOrderDocumentOwner(WorkOrdersDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.WorkOrder;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.WorkOrders.AnyAsync(x => x.Id == ownerId, ct);
}
