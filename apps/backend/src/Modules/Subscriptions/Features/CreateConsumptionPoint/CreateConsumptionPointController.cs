using Kcetas.Subscriptions.Contracts;
using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Locations.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Subscriptions.Features.CreateConsumptionPoint;

public sealed record CreateConsumptionPointRequest(
    // Dış sistemden (PYS) gelen tekil kod; boşsa sistem üretir.
    [MaxLength(ConsumptionPoint.UniqueCodeMaxLength), RegularExpression("^[A-Za-z0-9-]+$")] string? UniqueCode,
    [Range(1, int.MaxValue)] int DistrictId,
    [Required, MaxLength(ConsumptionPoint.NeighborhoodMaxLength)] string Neighborhood,
    [MaxLength(ConsumptionPoint.BuildingNoMaxLength)] string? BuildingNo,
    [MaxLength(ConsumptionPoint.UnitNoMaxLength)] string? UnitNo,
    [Required, MaxLength(ConsumptionPoint.AddressLineMaxLength)] string AddressLine,
    [Range(-90, 90)] decimal? Latitude,
    [Range(-180, 180)] decimal? Longitude,
    [Range(0.01, (double)ConsumptionPoint.MaxConnectionPowerKw)] decimal ConnectionPowerKw,
    [Required] ConsumerGroup? ConsumerGroup) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude is null != Longitude is null)
        {
            yield return new("Latitude and longitude must be given together.", [nameof(Latitude), nameof(Longitude)]);
        }
    }
}

// POST /consumption-points -> yeni tüketim noktası ("bağlantı bekliyor" durumunda).
// İlçe yoksa 400; tekil kod kullanılıyorsa 409.
[ApiController]
[Route("consumption-points")]
[Authorize]
public class CreateConsumptionPointController(
    SubscriptionsDbContext db,
    IDistricts districts,
    TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ConsumptionPointResponse>(201)]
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

        var code = string.IsNullOrWhiteSpace(request.UniqueCode) ? null : request.UniqueCode.Trim().ToUpperInvariant();

        if (code is not null && await db.ConsumptionPoints.AnyAsync(x => x.UniqueCode == code, ct))
        {
            return Conflict("A consumption point with this unique code already exists.");
        }

        var point = ConsumptionPoint.Create(
            code, request.DistrictId, request.Neighborhood, request.BuildingNo, request.UnitNo,
            request.AddressLine, request.Latitude, request.Longitude, request.ConnectionPowerKw,
            request.ConsumerGroup!.Value, userId, clock.GetUtcNow());

        db.ConsumptionPoints.Add(point);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("A consumption point with this unique code already exists.");
        }

        return Created($"/consumption-points/{point.Id}", ConsumptionPointResponse.From(point));
    }
}
