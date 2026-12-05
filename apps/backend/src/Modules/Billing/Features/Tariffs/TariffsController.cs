using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Kcetas.Subscriptions.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Features.Tariffs;

public sealed record CreateTariffRequest(
    [Required] ConsumerGroup? ConsumerGroup,
    [Required] DateOnly? ValidFrom,
    [Range(0, (double)TariffRate.MaxUnitPrice)] decimal EnergyUnitPrice,
    [Range(0, (double)TariffRate.MaxUnitPrice)] decimal DistributionUnitPrice,
    [Range(0, (double)TariffRate.MaxRate)] decimal ConsumptionTaxRate,
    [Range(0, (double)TariffRate.MaxRate)] decimal VatRate);

public sealed record TariffResponse(
    Guid Id, ConsumerGroup ConsumerGroup, DateOnly ValidFrom, decimal EnergyUnitPrice, decimal DistributionUnitPrice,
    decimal ConsumptionTaxRate, decimal VatRate)
{
    public static TariffResponse From(TariffRate t) => new(
        t.Id, t.ConsumerGroup, t.ValidFrom, t.EnergyUnitPrice, t.DistributionUnitPrice, t.ConsumptionTaxRate, t.VatRate);
}

//   GET  /tariffs?consumerGroup=Residential   -> fiyat geçmişi (yeniden eskiye)
//   POST /tariffs                              -> yeni fiyat, bir tarihten itibaren (Admin, faturalama uzmanı)
// Mevcut fiyat değiştirilmez: geçmiş faturalar kendi tarifelerine bağlı kalır.
[ApiController]
[Route("tariffs")]
[Authorize]
public class TariffsController(BillingDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IEnumerable<TariffResponse>>(200)]
    public async Task<IActionResult> List([FromQuery] ConsumerGroup? consumerGroup, CancellationToken ct)
    {
        var query = db.TariffRates.AsNoTracking();

        if (consumerGroup is not null) query = query.Where(x => x.ConsumerGroup == consumerGroup);

        var items = await query.OrderBy(x => x.ConsumerGroup).ThenByDescending(x => x.ValidFrom).ToListAsync(ct);

        return Ok(items.Select(TariffResponse.From));
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.ManageTariffs)]
    public async Task<IActionResult> Create(CreateTariffRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var group = request.ConsumerGroup!.Value;
        var validFrom = request.ValidFrom!.Value;

        if (await db.TariffRates.AnyAsync(x => x.ConsumerGroup == group && x.ValidFrom == validFrom, ct))
        {
            return Conflict("There is already a tariff for this group from that date.");
        }

        var tariff = TariffRate.Create(group, validFrom, request.EnergyUnitPrice, request.DistributionUnitPrice,
            request.ConsumptionTaxRate, request.VatRate, userId, clock.GetUtcNow());

        db.TariffRates.Add(tariff);
        await db.SaveChangesAsync(ct);

        return Created($"/tariffs?consumerGroup={group}", TariffResponse.From(tariff));
    }
}
