using Kcetas.Auth.Contracts;
using System.ComponentModel.DataAnnotations;
using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.PointMeter;

public sealed record InstallMeterRequest([Required] Guid? MeterId);

// The meter at a consumption point:
//   GET    /consumption-points/{id}/meter  -> the installed meter (404 if none)
//   PUT    /consumption-points/{id}/meter  -> install a meter from stock
//   DELETE /consumption-points/{id}/meter  -> remove the installed meter
// || Consistency: ONLY Meters knows which point a meter is at (Meter.ConsumptionPointId). Subscriptions has no
// separate "the point's meter" column. So an operation ends with a single save in a single module; there is no
// half-done state like "Meters saved, Subscriptions could not".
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

    // In the field, installation/removal is now done through work orders (index + seal
    // required). These direct endpoints are Admin-only: for data fixes / emergencies.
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
