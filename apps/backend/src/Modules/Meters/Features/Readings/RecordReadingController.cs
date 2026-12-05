using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Meters.Features.Readings;

// Okunduysa:   { "type": "Periodic", "value": 1234.5 }
// Okunamadıysa: { "unreadableReason": "PremisesLocked", "note": "..." }
public sealed record RecordReadingRequest(
    ReadingType Type = ReadingType.Periodic,
    ReadingSource Source = ReadingSource.Manual,
    [Range(0, (double)MeterReading.MaxValue)] decimal? Value = null,
    UnreadableReason? UnreadableReason = null,
    [MaxLength(MeterReading.NoteMaxLength)] string? Note = null,
    // Saha cihazındaki okuma anı; verilmezse "şimdi".
    DateTimeOffset? ReadAt = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Value is null == UnreadableReason is null)
            yield return new("Give either a value or an unreadable reason.", [nameof(Value), nameof(UnreadableReason)]);

        if (UnreadableReason == Domain.UnreadableReason.Other && string.IsNullOrWhiteSpace(Note))
            yield return new("A note is required when the reason is Other.", [nameof(Note)]);

        // Son / kesme / değişim okumaları anomali kontrolünden muaf; serbestçe seçilebilseler herkes
        // tipi değiştirip onay adımını atlayabilirdi. Bu tipler kendi iş akışlarından (iş emirleri) gelecek.
        if (Type is not (ReadingType.Periodic or ReadingType.Initial))
            yield return new("This reading type can only be recorded by its work order.", [nameof(Type)]);

        if (UnreadableReason is not null && Type != ReadingType.Periodic)
            yield return new("Only a periodic reading can be unreadable.", [nameof(Type)]);
    }
}

// POST /meters/{id}/readings -> takılı sayaçtan okuma. Anomali varsa "doğrulama bekliyor" olur.
[ApiController]
[Route("meters/{id:guid}/readings")]
[Authorize]
public class RecordReadingController(MetersDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Record(Guid id, RecordReadingRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var meter = await db.Meters.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

        if (meter is null)
        {
            return NotFound();
        }

        if (meter.Status != MeterStatus.Installed)
        {
            return Conflict("Only an installed meter can be read.");
        }

        if (await db.MeterReadings.AnyAsync(x => x.MeterId == id && x.Status == ReadingStatus.PendingReview, ct))
        {
            return Conflict("This meter has a reading pending review. Approve or reject it first.");
        }

        var now = clock.GetUtcNow();
        var readAt = request.ReadAt ?? now;

        if (readAt > now + MeterReading.ClockTolerance)
            ModelState.AddModelError(nameof(request.ReadAt), "A reading cannot be in the future.");
        else if (readAt < meter.InstalledAt)
            ModelState.AddModelError(nameof(request.ReadAt), "A reading cannot be before the meter was installed.");

        MeterReading reading;

        if (request.UnreadableReason is { } reason)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            reading = MeterReading.RecordUnreadable(meter, request.Source, reason, request.Note, readAt, userId, now);
        }
        else
        {
            // Son geçerli okumalar (yeniden eskiye): önceki okuma + anomali için ortalama.
            var recent = await db.MeterReadings
                .AsNoTracking()
                .Where(x => x.MeterId == id && x.Value != null
                            && (x.Status == ReadingStatus.Approved || x.Status == ReadingStatus.Billed))
                .OrderByDescending(x => x.ReadAt)
                .Take(ReadingRules.TypicalWindow + 1)
                .ToListAsync(ct);

            var previous = recent.FirstOrDefault();
            var hasReadingSinceInstall = previous is not null && previous.ReadAt >= meter.InstalledAt;

            if (previous is not null && readAt <= previous.ReadAt)
                ModelState.AddModelError(nameof(request.ReadAt), $"A reading must be after the previous one ({previous.ReadAt:O}).");

            if (previous is not null && request.Value < previous.Value)
                ModelState.AddModelError(nameof(request.Value),
                    $"A reading cannot be lower than the previous one ({previous.Value!.Value.ToString(CultureInfo.InvariantCulture)}).");

            if (request.Type == ReadingType.Initial && hasReadingSinceInstall)
                ModelState.AddModelError(nameof(request.Type), "An initial reading is only allowed before any other reading at this installation.");

            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            reading = MeterReading.Record(
                meter, request.Type, request.Source, request.Value!.Value, previous, hasReadingSinceInstall,
                ReadingRules.TypicalDailyConsumption(recent), request.Note, readAt, userId, now);
        }

        db.MeterReadings.Add(reading);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Aynı sayaç + aynı an, ya da aynı anda iki "bekleyen" okuma: unique index'ler yakalar.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This reading conflicts with another reading of the meter. Reload and try again.");
        }

        return Created($"/meters/{id}/readings/{reading.Id}", MeterReadingResponse.From(reading));
    }
}
