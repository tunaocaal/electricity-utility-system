using Kcetas.Meters.Contracts;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Integration;

internal sealed class MeterReadings(MetersDbContext db) : IMeterReadings
{
    public async Task<ValidReading?> FindLatestValidAtAsync(Guid consumptionPointId, CancellationToken ct)
    {
        var meter = await db.Meters
            .Where(x => x.ConsumptionPointId == consumptionPointId)
            .Select(x => new { x.Id, x.InstalledAt })
            .FirstOrDefaultAsync(ct);

        if (meter is null)
        {
            return null;
        }

        // Only readings after this installation: if the meter was at another point before, the readings there do not count.
        return await db.MeterReadings
            .Where(x => x.MeterId == meter.Id && x.ConsumptionPointId == consumptionPointId
                        && x.ReadAt >= meter.InstalledAt && x.Value != null
                        && (x.Status == ReadingStatus.Approved || x.Status == ReadingStatus.Billed))
            .OrderByDescending(x => x.ReadAt)
            .Select(x => new ValidReading(x.Id, x.MeterId, x.Value!.Value, x.ReadAt))
            .FirstOrDefaultAsync(ct);
    }

    public Task<ValidReading?> FindAsync(Guid readingId, CancellationToken ct) =>
        db.MeterReadings
            .Where(x => x.Id == readingId && x.Value != null)
            .Select(x => new ValidReading(x.Id, x.MeterId, x.Value!.Value, x.ReadAt))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<PeriodReading>> ListAtPointAfterAsync(Guid consumptionPointId, DateTimeOffset after, CancellationToken ct)
    {
        var rows = await db.MeterReadings
            .AsNoTracking()
            .Where(x => x.ConsumptionPointId == consumptionPointId && x.ReadAt > after)
            .OrderBy(x => x.ReadAt)
            .ToListAsync(ct);

        return rows
            .Select(x => new PeriodReading(x.Id, x.MeterId, x.Type.ToString(), x.Status.ToString(), x.Value, x.Consumption, x.ReadAt))
            .ToList();
    }

    public async Task MarkBilledAsync(Guid invoiceId, IReadOnlyCollection<Guid> readingIds, CancellationToken ct)
    {
        var readings = await db.MeterReadings.Where(x => readingIds.Contains(x.Id)).ToListAsync(ct);

        foreach (var r in readings)
        {
            r.MarkBilled(invoiceId);
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task UnmarkBilledAsync(Guid invoiceId, CancellationToken ct)
    {
        var readings = await db.MeterReadings.Where(x => x.BilledInvoiceId == invoiceId).ToListAsync(ct);

        foreach (var r in readings)
        {
            r.UnmarkBilled(invoiceId);
        }

        await db.SaveChangesAsync(ct);
    }
}
