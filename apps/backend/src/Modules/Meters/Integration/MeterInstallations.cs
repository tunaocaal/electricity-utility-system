using Kcetas.Meters.Contracts;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Meters.Integration;

// Implementation of IMeterInstallations (inside Meters, internal).
internal sealed class MeterInstallations(MetersDbContext db, TimeProvider clock) : IMeterInstallations
{
    public async Task<InstallMeterResult> InstallAsync(Guid meterId, Guid consumptionPointId, CancellationToken ct)
    {
        var meter = await db.Meters.FirstOrDefaultAsync(x => x.Id == meterId, ct);

        if (meter is null)
        {
            return InstallMeterResult.MeterNotFound;
        }

        if (meter.Status != MeterStatus.InStock)
        {
            return InstallMeterResult.MeterNotInStock;
        }

        if (await db.Meters.AnyAsync(x => x.ConsumptionPointId == consumptionPointId, ct))
        {
            return InstallMeterResult.PointAlreadyHasMeter;
        }

        meter.Install(consumptionPointId, clock.GetUtcNow());

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // If another request installed a meter at the same point between the check above
        // and the save, the partial unique index (see MetersDbContext) catches it: 23505 =
        // unique_violation.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return InstallMeterResult.PointAlreadyHasMeter;
        }

        return InstallMeterResult.Installed;
    }

    public async Task<bool> RemoveFromAsync(Guid consumptionPointId, CancellationToken ct)
    {
        var meter = await db.Meters.FirstOrDefaultAsync(x => x.ConsumptionPointId == consumptionPointId, ct);

        if (meter is null)
        {
            return false;
        }

        meter.Remove();
        await db.SaveChangesAsync(ct);

        return true;
    }

    public Task<InstalledMeter?> FindInstalledAtAsync(Guid consumptionPointId, CancellationToken ct)
    {
        return db.Meters
            .Where(x => x.ConsumptionPointId == consumptionPointId)
            .Select(x => new InstalledMeter(x.Id, x.SerialNumber, x.InstalledAt!.Value))
            .FirstOrDefaultAsync(ct);
    }
}
