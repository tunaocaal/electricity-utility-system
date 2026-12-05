using Kcetas.Documents.Contracts;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Integration;

// Checks that the owner exists when a document is uploaded (the Documents module does not know this module).
internal sealed class MeterReadingDocumentOwner(MetersDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.MeterReading;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.MeterReadings.AnyAsync(x => x.Id == ownerId, ct);
}
