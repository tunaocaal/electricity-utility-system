using Kcetas.Documents.Contracts;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.WorkOrders.Integration;

// Checks that the owner exists when a document is uploaded (the Documents module does not know this module).
internal sealed class WorkOrderDocumentOwner(WorkOrdersDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.WorkOrder;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.WorkOrders.AnyAsync(x => x.Id == ownerId, ct);
}
