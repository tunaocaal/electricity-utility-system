using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Locations.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kcetas.Subscriptions.Features.CreateConsumptionPoint;

public sealed record CreateConsumptionPointRequest(
    [Range(1, int.MaxValue)] int DistrictId,
    [Required, MaxLength(ConsumptionPoint.NeighborhoodMaxLength)] string Neighborhood,
    [MaxLength(ConsumptionPoint.BuildingNoMaxLength)] string? BuildingNo,
    [MaxLength(ConsumptionPoint.UnitNoMaxLength)] string? UnitNo,
    [Required, MaxLength(ConsumptionPoint.AddressLineMaxLength)] string AddressLine,
    [Range(0.01, (double)ConsumptionPoint.MaxConnectionPowerKw)] decimal ConnectionPowerKw,
    [Required] ConsumerGroup? ConsumerGroup);

// POST /consumption-points -> yeni tüketim noktası. İlçe yoksa 400.
[ApiController]
[Route("consumption-points")]
[Authorize]
public class CreateConsumptionPointController(
    SubscriptionsDbContext db,
    IDistricts districts,
    TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateConsumptionPointRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        // Modüller arası soru: ilçe gerçekten var mı? locations şemasına dokunmuyoruz,
        // Locations'a kendi arayüzüyle soruyoruz.
        if (await districts.FindAsync(request.DistrictId, ct) is null)
        {
            ModelState.AddModelError(nameof(request.DistrictId), "District not found.");
            return ValidationProblem(ModelState);
        }

        var point = ConsumptionPoint.Create(
            request.DistrictId, request.Neighborhood, request.BuildingNo, request.UnitNo,
            request.AddressLine, request.ConnectionPowerKw, request.ConsumerGroup!.Value,
            userId, clock.GetUtcNow());

        db.ConsumptionPoints.Add(point);
        await db.SaveChangesAsync(ct);

        return Created($"/consumption-points/{point.Id}", ConsumptionPointResponse.From(point));
    }
}
