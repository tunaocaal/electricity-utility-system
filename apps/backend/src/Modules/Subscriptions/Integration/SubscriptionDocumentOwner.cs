using Kcetas.Documents.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

// Belge yüklenirken sahibin varlık kontrolü (Documents modülü bu modülü tanımaz).
internal sealed class SubscriptionDocumentOwner(SubscriptionsDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.Subscription;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.Subscriptions.AnyAsync(x => x.Id == ownerId, ct);
}
