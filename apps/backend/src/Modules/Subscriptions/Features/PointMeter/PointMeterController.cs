using Kcetas.Auth.Contracts;
using System.ComponentModel.DataAnnotations;
using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.PointMeter;

public sealed record InstallMeterRequest([Required] Guid? MeterId);

// Bir tüketim noktasındaki sayaç:
//   GET    /consumption-points/{id}/meter  -> takılı sayaç (yoksa 404)
//   PUT    /consumption-points/{id}/meter  -> depodaki bir sayacı tak
//   DELETE /consumption-points/{id}/meter  -> takılı sayacı sök
//
// Tutarlılık: sayacın hangi noktada olduğu bilgisini SADECE Meters tutuyor (Meter.ConsumptionPointId).
// Subscriptions tarafında ayrıca "noktanın sayacı" kolonu yok. Böylece bir işlem tek modülün tek
// veritabanı kaydıyla biter; "Meters kaydetti, Subscriptions kaydedemedi" gibi yarım kalma olmaz.
[ApiController]
[Route("consumption-points/{id:guid}/meter")]
[Authorize]
public class PointMeterController(SubscriptionsDbContext db, IMeterInstallations meters) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        if (!await PointExists(id, ct))
        {
            return NotFound("Consumption point not found.");
        }

        var meter = await meters.FindInstalledAtAsync(id, ct);

        return meter is null ? NotFound("No meter is installed at this consumption point.") : Ok(meter);
    }

    // Sahada bağlama/sökme artık iş emriyle yapılır (endeks + mühür zorunlu). Bu doğrudan uçlar
    // sadece Admin'e açık: veri düzeltme / acil durum için.
    [HttpPut]
    [Authorize(Policy = AuthPolicies.ManageMeterInstallations)]
    public async Task<IActionResult> Install(Guid id, InstallMeterRequest request, CancellationToken ct)
    {
        if (!await PointExists(id, ct))
        {
            return NotFound("Consumption point not found.");
        }

        var result = await meters.InstallAsync(request.MeterId!.Value, id, ct);

        return result switch
        {
            InstallMeterResult.Installed => Ok(await meters.FindInstalledAtAsync(id, ct)),
            InstallMeterResult.MeterNotFound => NotFound("Meter not found."),
            InstallMeterResult.MeterNotInStock => Conflict("Only a meter in stock can be installed."),
            InstallMeterResult.PointAlreadyHasMeter => Conflict("This consumption point already has a meter. Remove it first."),
            _ => throw new InvalidOperationException($"Unexpected result {result}.")
        };
    }

    [HttpDelete]
    [Authorize(Policy = AuthPolicies.ManageMeterInstallations)]
    public async Task<IActionResult> Remove(Guid id, CancellationToken ct)
    {
        if (!await PointExists(id, ct))
        {
            return NotFound("Consumption point not found.");
        }

        return await meters.RemoveFromAsync(id, ct)
            ? NoContent()
            : NotFound("No meter is installed at this consumption point.");
    }

    private Task<bool> PointExists(Guid id, CancellationToken ct) => db.ConsumptionPoints.AnyAsync(x => x.Id == id, ct);
}
