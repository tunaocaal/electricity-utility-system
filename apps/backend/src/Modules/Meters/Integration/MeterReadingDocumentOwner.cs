using Kcetas.Documents.Contracts;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Integration;

// Belge yüklenirken sahibin varlık kontrolü (Documents modülü bu modülü tanımaz).
internal sealed class MeterReadingDocumentOwner(MetersDbContext db) : IDocumentOwner
{
    public DocumentOwnerType Type => DocumentOwnerType.MeterReading;

    public Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct) => db.MeterReadings.AnyAsync(x => x.Id == ownerId, ct);
}
