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

        // Sadece bu takılmadan sonraki okumalar: sayaç daha önce başka noktadaysa oradaki okumalar sayılmaz.
        return await db.MeterReadings
            .Where(x => x.MeterId == meter.Id && x.ConsumptionPointId == consumptionPointId
                        && x.ReadAt >= meter.InstalledAt && x.Value != null
                        && (x.Status == ReadingStatus.Approved || x.Status == ReadingStatus.Billed))
            .OrderByDescending(x => x.ReadAt)
            .Select(x => new ValidReading(x.Id, x.MeterId, x.Value!.Value, x.ReadAt))
            .FirstOrDefaultAsync(ct);
    }
}
