using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.CreateMeter;

public sealed record CreateMeterRequest(
    [Required, MaxLength(Meter.SerialNumberMaxLength)] string SerialNumber,
    [MaxLength(Meter.BrandMaxLength)] string? Brand,
    [MaxLength(Meter.ModelMaxLength)] string? Model,
    // Üst sınır (bu yıl) "bugün"e bağlı olduğu için attribute'la değil Meter.Create içinde kontrol ediliyor.
    [Range(Meter.MinManufactureYear, 9999)] int ManufactureYear,
    [Required] MeterPhase? Phase,
    [Range(0.0001, (double)Meter.MaxMultiplier)] decimal Multiplier = 1);

// POST /meters -> depoya yeni sayaç. Giriş yapmış herkes (Admin, Staff). Seri no varsa 409.
[ApiController]
[Route("meters")]
[Authorize]
public class CreateMeterController(MetersDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<MeterResponse>(201)]
    public async Task<IActionResult> Create(CreateMeterRequest request, CancellationToken ct)
    {
        // Modüller arası ilk bağlantı: kullanıcı Id'sini Auth.Contracts'tan okuyoruz.
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var now = clock.GetUtcNow();

        if (request.ManufactureYear > now.Year)
        {
            ModelState.AddModelError(nameof(request.ManufactureYear), $"Manufacture year cannot be after {now.Year}.");
            return ValidationProblem(ModelState);
        }

        var serial = request.SerialNumber.Trim().ToUpperInvariant();

        if (await db.Meters.AnyAsync(x => x.SerialNumber == serial, ct))
        {
            return Conflict("A meter with this serial number already exists.");
        }

        var meter = Meter.Create(
            serial, request.Brand, request.Model, request.ManufactureYear,
            request.Phase!.Value, request.Multiplier, userId, now);

        db.Meters.Add(meter);
        await db.SaveChangesAsync(ct);

        return Created($"/meters/{meter.Id}", MeterResponse.From(meter));
    }
}
