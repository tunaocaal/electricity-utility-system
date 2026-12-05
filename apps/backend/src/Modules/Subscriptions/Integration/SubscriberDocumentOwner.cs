using Kcetas.Documents.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Integration;

// Checks that the owner exists when a document is uploaded (the Documents module does not know this module).
internal sealed class SubscriberDocumentOwner(SubscriptionsDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.Subscriber;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.Subscribers.AnyAsync(x => x.Id == ownerId, ct);
}
