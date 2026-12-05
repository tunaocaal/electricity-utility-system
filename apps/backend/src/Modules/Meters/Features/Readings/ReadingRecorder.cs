using System.Globalization;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Kcetas.Settings.Contracts;
using Npgsql;

namespace Kcetas.Meters.Features.Readings;

public enum RecordStatus
{
    Created,
    Duplicate,      // already recorded with the same clientId (sync retry): treat as success
    MeterNotFound,
    Conflict,       // meter not installed / reading pending / conflict
    Invalid         // field errors (Errors)
}

public sealed record RecordOutcome(RecordStatus Status, MeterReading? Reading, string? Message, IReadOnlyDictionary<string, string[]>? Errors)
{
    public static RecordOutcome Fail(RecordStatus status, string message) => new(status, null, message, null);
}

// Reading rules in one place: the single endpoint (POST /meters/{id}/readings) and the field
// device's batch sync (POST /sync/readings) use the same.
public sealed class ReadingRecorder(MetersDbContext db, TimeProvider clock, ISystemParameters parameters)
{
    // clientId: the Id the field device gave the reading (offline queue). If the same Id comes again, no new record is created.
    public async Task<RecordOutcome> RecordAsync(Guid meterId, RecordReadingRequest request, Guid? clientId, Guid userId, CancellationToken ct)
    {
        if (clientId is { } cid && await db.MeterReadings.AsNoTracking().FirstOrDefaultAsync(x => x.ClientId == cid, ct) is { } earlier)
        {
            return new RecordOutcome(RecordStatus.Duplicate, earlier, null, null);
        }

        var meter = await db.Meters.AsNoTracking().FirstOrDefaultAsync(x => x.Id == meterId, ct);

        if (meter is null) return RecordOutcome.Fail(RecordStatus.MeterNotFound, "Meter not found.");
        if (meter.Status != MeterStatus.Installed) return RecordOutcome.Fail(RecordStatus.Conflict, "Only an installed meter can be read.");

        if (await db.MeterReadings.AnyAsync(x => x.MeterId == meterId && x.Status == ReadingStatus.PendingReview, ct))
        {
            return RecordOutcome.Fail(RecordStatus.Conflict, "This meter has a reading pending review. Approve or reject it first.");
        }

        var errors = new Dictionary<string, string[]>();
        void Error(string field, string message) => errors[field] = [message];

        var now = clock.GetUtcNow();
        var readAt = request.ReadAt ?? now;

        if (readAt > now + MeterReading.ClockTolerance) Error(nameof(request.ReadAt), "A reading cannot be in the future.");
        else if (readAt < meter.InstalledAt) Error(nameof(request.ReadAt), "A reading cannot be before the meter was installed.");

        MeterReading reading;

        if (request.UnreadableReason is { } reason)
        {
            if (errors.Count > 0) return new RecordOutcome(RecordStatus.Invalid, null, null, errors);

            reading = MeterReading.RecordUnreadable(meter, request.Source, reason, request.Note, readAt, userId, now);
        }
        else
        {
            // Recent valid readings (newest first): the previous reading + the average for the anomaly check.
            var recent = await db.MeterReadings
                .AsNoTracking()
                .Where(x => x.MeterId == meterId && x.Value != null
                            && (x.Status == ReadingStatus.Approved || x.Status == ReadingStatus.Billed))
                .OrderByDescending(x => x.ReadAt)
                .Take(ReadingRules.TypicalWindow + 1)
                .ToListAsync(ct);

            var previous = recent.FirstOrDefault();
            var hasReadingSinceInstall = previous is not null && previous.ReadAt >= meter.InstalledAt;

            if (previous is not null && readAt <= previous.ReadAt)
                Error(nameof(request.ReadAt), $"A reading must be after the previous one ({previous.ReadAt:O}).");

            if (previous is not null && request.Value < previous.Value)
                Error(nameof(request.Value), $"A reading cannot be lower than the previous one ({previous.Value!.Value.ToString(CultureInfo.InvariantCulture)}).");

            if (request.Type == ReadingType.Initial && hasReadingSinceInstall)
                Error(nameof(request.Type), "An initial reading is only allowed before any other reading at this installation.");

            if (errors.Count > 0) return new RecordOutcome(RecordStatus.Invalid, null, null, errors);

            var factor = (await parameters.GetAsync(ct)).HighConsumptionFactor;

            reading = MeterReading.Record(
                meter, request.Type, request.Source, request.Value!.Value, previous, hasReadingSinceInstall,
                ReadingRules.TypicalDailyConsumption(recent), request.Note, readAt, userId, now,
                highConsumptionFactor: factor);
        }

        if (clientId is { } id) reading.SetClientId(id);

        db.MeterReadings.Add(reading);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Same meter + same moment, two "pending" readings at once, or the same clientId: caught by the unique indexes.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();

            if (clientId is { } again && await db.MeterReadings.AsNoTracking().FirstOrDefaultAsync(x => x.ClientId == again, ct) is { } same)
            {
                return new RecordOutcome(RecordStatus.Duplicate, same, null, null);
            }

            return RecordOutcome.Fail(RecordStatus.Conflict, "This reading conflicts with another reading of the meter. Reload and try again.");
        }

        return new RecordOutcome(RecordStatus.Created, reading, null, null);
    }
}
