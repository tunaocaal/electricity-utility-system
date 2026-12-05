using Kcetas.Documents.Contracts;
using Kcetas.Documents.Domain;
using Kcetas.Documents.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Documents.Integration;

internal sealed class DocumentStore(DocumentsDbContext db, TimeProvider clock) : IDocuments
{
    public async Task<Guid> StoreAsync(NewDocument document, CancellationToken ct)
    {
        var entity = Document.Create(document, clock.GetUtcNow());
        db.Documents.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }

    public Task<int> CountAsync(DocumentOwnerType ownerType, Guid ownerId, IReadOnlyCollection<DocumentKind> kinds, CancellationToken ct) =>
        db.Documents.CountAsync(x => x.OwnerType == ownerType && x.OwnerId == ownerId && kinds.Contains(x.Kind), ct);
}
