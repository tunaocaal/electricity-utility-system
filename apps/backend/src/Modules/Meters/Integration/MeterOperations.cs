using System.Globalization;
using Kcetas.Meters.Contracts;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Meters.Integration;

// IMeterOperations'ın uygulaması. Her komut açık bir transaction içinde: ya hepsi ya hiçbiri.
internal sealed class MeterOperations(MetersDbContext db, TimeProvider clock) : IMeterOperations
{
    public Task<MeterOperationResult> InstallAsync(InstallMeterCommand c, CancellationToken ct) =>
        Run(c.WorkOrderId, async () =>
        {
            var meter = await db.Meters.FirstOrDefaultAsync(x => x.Id == c.MeterId, ct);
            if (meter is null) return new(MeterOperationStatus.MeterNotFound);
            if (meter.Status != MeterStatus.InStock) return new(MeterOperationStatus.MeterNotInStock, $"Meter is {meter.Status}.");
            if (await db.Meters.AnyAsync(x => x.ConsumptionPointId == c.ConsumptionPointId, ct))
                return new(MeterOperationStatus.PointAlreadyHasMeter);

            meter.Install(c.ConsumptionPointId, c.DoneAt, c.SealNumber);
            await db.SaveChangesAsync(ct);

            return await AddReading(meter, ReadingType.Initial, c.InitialReading, c.DoneAt, c.DoneByUserId, c.WorkOrderId, ct);
        }, ct);

    public Task<MeterOperationResult> RemoveAsync(RemoveMeterCommand c, CancellationToken ct) =>
        Run(c.WorkOrderId, async () =>
        {
            var meter = await db.Meters.FirstOrDefaultAsync(x => x.ConsumptionPointId == c.ConsumptionPointId, ct);
            if (meter is null) return new(MeterOperationStatus.NoMeterAtPoint);

            // Önce son endeks (sayaç takılıyken okunur), sonra sökme.
            var reading = await AddReading(meter, ReadingType.Final, c.FinalReading, c.DoneAt, c.DoneByUserId, c.WorkOrderId, ct);
            if (!reading.Succeeded) return reading;

            meter.Remove();
            await db.SaveChangesAsync(ct);
            return new(MeterOperationStatus.Done);
        }, ct);

    public Task<MeterOperationResult> ReplaceAsync(ReplaceMeterCommand c, CancellationToken ct) =>
        Run(c.WorkOrderId, async () =>
        {
            var oldMeter = await db.Meters.FirstOrDefaultAsync(x => x.ConsumptionPointId == c.ConsumptionPointId, ct);
            if (oldMeter is null) return new(MeterOperationStatus.NoMeterAtPoint);

            var newMeter = await db.Meters.FirstOrDefaultAsync(x => x.Id == c.NewMeterId, ct);
            if (newMeter is null) return new(MeterOperationStatus.MeterNotFound);
            if (newMeter.Status != MeterStatus.InStock) return new(MeterOperationStatus.MeterNotInStock, $"New meter is {newMeter.Status}.");

            var final = await AddReading(oldMeter, ReadingType.MeterChange, c.OldMeterFinalReading, c.DoneAt, c.DoneByUserId, c.WorkOrderId, ct);
            if (!final.Succeeded) return final;

            // Eskiyi söküp KAYDET, sonra yeniyi tak: ikisi aynı SaveChanges'te olsaydı EF güncellemeleri
            // hangi sırayla yollayacağını garanti etmez; yeni sayaç önce yazılırsa "bir noktada tek sayaç"
            // unique index'i patlardı. Aynı transaction içinde iki ayrı SaveChanges bu yüzden.
            oldMeter.Remove();
            await db.SaveChangesAsync(ct);

            newMeter.Install(c.ConsumptionPointId, c.DoneAt, c.SealNumber);
            await db.SaveChangesAsync(ct);

            // Aynı an olabilir: eski ve yeni sayacın okumaları farklı sayaçlara ait, çakışmazlar.
            return await AddReading(newMeter, ReadingType.MeterChange, c.NewMeterInitialReading, c.DoneAt, c.DoneByUserId, c.WorkOrderId, ct);
        }, ct);

    public Task<MeterOperationResult> RecordDisconnectionAsync(DisconnectionCommand c, CancellationToken ct) =>
        Run(c.WorkOrderId, async () =>
        {
            var meter = await db.Meters.FirstOrDefaultAsync(x => x.ConsumptionPointId == c.ConsumptionPointId, ct);
            if (meter is null) return new(MeterOperationStatus.NoMeterAtPoint);

            // Kesmede sayaç yeniden mühürlenir (müdahale edilirse kırılır).
            meter.Reseal(c.SealNumber);

            return await AddReading(meter, ReadingType.Disconnection, c.Reading, c.DoneAt, c.DoneByUserId, c.WorkOrderId, ct);
        }, ct);

    public Task<MeterOperationResult> RecordFinalReadingAsync(FinalReadingCommand c, CancellationToken ct) =>
        Run(c.WorkOrderId, async () =>
        {
            var meter = await db.Meters.FirstOrDefaultAsync(x => x.ConsumptionPointId == c.ConsumptionPointId, ct);
            if (meter is null) return new(MeterOperationStatus.NoMeterAtPoint);

            return await AddReading(meter, ReadingType.Final, c.Reading, c.DoneAt, c.DoneByUserId, c.WorkOrderId, ct);
        }, ct);

    public async Task<MeterOperationResult> ResealAsync(Guid consumptionPointId, string sealNumber, CancellationToken ct)
    {
        var meter = await db.Meters.FirstOrDefaultAsync(x => x.ConsumptionPointId == consumptionPointId, ct);
        if (meter is null) return new(MeterOperationStatus.NoMeterAtPoint);

        meter.Reseal(sealNumber);
        await db.SaveChangesAsync(ct);
        return new(MeterOperationStatus.Done);
    }

    // Ortak iskelet: idempotency kontrolü + transaction + hata olursa geri al.
    private async Task<MeterOperationResult> Run(Guid workOrderId, Func<Task<MeterOperationResult>> operation, CancellationToken ct)
    {
        if (await db.MeterReadings.AnyAsync(x => x.WorkOrderId == workOrderId, ct))
        {
            return new(MeterOperationStatus.AlreadyApplied);
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        try
        {
            var result = await operation();

            if (result.Succeeded)
            {
                await tx.CommitAsync(ct);
            }
            else
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();   // yarım kalan değişiklikler bu DbContext'te asılı kalmasın
            }

            return result;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return new(MeterOperationStatus.PointAlreadyHasMeter, "Another operation changed this meter or point at the same time.");
        }
    }

    // İş emrinden gelen okuma. Kurallar domain'de (MeterReading.Record); burada sadece önceki geçerli okumayı bulup veriyoruz.
    private async Task<MeterOperationResult> AddReading(
        Meter meter, ReadingType type, decimal value, DateTimeOffset at, Guid userId, Guid workOrderId, CancellationToken ct)
    {
        var previous = await db.MeterReadings
            .Where(x => x.MeterId == meter.Id && x.Value != null
                        && (x.Status == ReadingStatus.Approved || x.Status == ReadingStatus.Billed))
            .OrderByDescending(x => x.ReadAt)
            .FirstOrDefaultAsync(ct);

        if (previous is not null && value < previous.Value)
        {
            return new(MeterOperationStatus.InvalidReading,
                $"Reading {value.ToString(CultureInfo.InvariantCulture)} is lower than the meter's previous reading {previous.Value!.Value.ToString(CultureInfo.InvariantCulture)}.");
        }

        if (previous is not null && at <= previous.ReadAt)
        {
            return new(MeterOperationStatus.InvalidReading, "The work order time must be after the meter's previous reading.");
        }

        var hasReadingSinceInstall = previous is not null && previous.ReadAt >= meter.InstalledAt;

        // İlk okuma kuralı için: bağlamada sayaç az önce takıldı, ondan sonraki okuma yok.
        var reading = MeterReading.Record(
            meter, type, ReadingSource.Manual, value, previous,
            hasReadingSinceInstall: type == ReadingType.Initial ? false : hasReadingSinceInstall,
            typicalDailyConsumption: null, note: null, at, userId, clock.GetUtcNow(), workOrderId);

        db.MeterReadings.Add(reading);
        await db.SaveChangesAsync(ct);

        return new(MeterOperationStatus.Done);
    }
}
