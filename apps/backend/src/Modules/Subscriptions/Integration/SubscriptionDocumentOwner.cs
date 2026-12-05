using Kcetas.Documents.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

// Checks that the owner exists when a document is uploaded (the Documents module does not know this module).
internal sealed class SubscriptionDocumentOwner(SubscriptionsDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.Subscription;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.Subscriptions.AnyAsync(x => x.Id == ownerId, ct);
}
