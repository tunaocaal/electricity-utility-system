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
    // The upper limit (this year) depends on "today", so it is checked in Meter.Create, not with an attribute.
    [Range(Meter.MinManufactureYear, 9999)] int ManufactureYear,
    [Required] MeterPhase? Phase,
    [Range(0.0001, (double)Meter.MaxMultiplier)] decimal Multiplier = 1);

// POST /meters -> a new meter into stock. Any signed-in user (Admin, Staff). 409 if the serial number exists.
[ApiController]
[Route("meters")]
[Authorize]
public class CreateMeterController(MetersDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<MeterResponse>(201)]
    public async Task<IActionResult> Create(CreateMeterRequest request, CancellationToken ct)
    {
        // The first cross-module link: we read the user Id through Auth.Contracts.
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
