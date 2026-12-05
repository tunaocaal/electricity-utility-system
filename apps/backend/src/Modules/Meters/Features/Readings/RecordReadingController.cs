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

public sealed record RecordReadingRequest(
    [Range(0, (double)MeterReading.MaxValue)] decimal Value,
    // Saha cihazındaki okuma anı; verilmezse "şimdi".
    DateTimeOffset? ReadAt);

// POST /meters/{id}/readings -> takılı sayaçtan okunan endeksi kaydet.
// Sayaç yoksa 404; takılı değilse 409; endeks önceki okumadan küçükse ya da tarih uygun değilse 400.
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

        var now = clock.GetUtcNow();
        var readAt = request.ReadAt ?? now;

        var previous = await db.MeterReadings
            .AsNoTracking()
            .Where(x => x.MeterId == id)
            .OrderByDescending(x => x.ReadAt)
            .FirstOrDefaultAsync(ct);

        // Domain kurallarını burada da kontrol edip anlaşılır 400 dönüyoruz; MeterReading.Create
        // yine de son savunma hattı olarak aynı kuralları uygular.
        if (readAt > now + MeterReading.ClockTolerance)
            ModelState.AddModelError(nameof(request.ReadAt), "A reading cannot be in the future.");
        else if (readAt < meter.InstalledAt)
            ModelState.AddModelError(nameof(request.ReadAt), "A reading cannot be before the meter was installed.");
        else if (previous is not null && readAt <= previous.ReadAt)
            ModelState.AddModelError(nameof(request.ReadAt), $"A reading must be after the previous one ({previous.ReadAt:O}).");

        if (previous is not null && request.Value < previous.Value)
            ModelState.AddModelError(nameof(request.Value), $"A reading cannot be lower than the previous one ({previous.Value.ToString(CultureInfo.InvariantCulture)}).");

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var reading = MeterReading.Create(meter, previous, request.Value, readAt, userId, now);

        db.MeterReadings.Add(reading);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Aynı sayaç + aynı an (iki kez gönderilen form gibi) -> (meter_id, read_at) unique index.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This meter already has a reading at that time.");
        }

        var consumption = previous is null ? (decimal?)null : MeterReading.Consumption(previous.Value, reading.Value, meter.Multiplier);

        return Created($"/meters/{id}/readings", new MeterReadingResponse(
            reading.Id, reading.MeterId, reading.ConsumptionPointId, reading.Value, reading.ReadAt,
            previous?.Value, consumption, reading.ReadByUserId));
    }
}

// Consumption: bir önceki okumadan bu yana tüketim (kWh, çarpan dahil). İlk okumada null.
public sealed record MeterReadingResponse(
    Guid Id,
    Guid MeterId,
    Guid ConsumptionPointId,
    decimal Value,
    DateTimeOffset ReadAt,
    decimal? PreviousValue,
    decimal? Consumption,
    Guid ReadByUserId);
