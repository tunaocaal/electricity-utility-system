using System.ComponentModel.DataAnnotations;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.Readings;

// GET /meters/{id}/readings?page=1&pageSize=20 -> en yeniden eskiye okumalar, her birinin tüketimiyle.
[ApiController]
[Route("meters/{id:guid}/readings")]
[Authorize]
public class ListReadingsController(MetersDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    public async Task<IActionResult> List(
        Guid id,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var multiplier = await db.Meters.Where(x => x.Id == id).Select(x => (decimal?)x.Multiplier).FirstOrDefaultAsync(ct);

        if (multiplier is null)
        {
            return NotFound();
        }

        var query = db.MeterReadings.AsNoTracking().Where(x => x.MeterId == id);

        var total = await query.CountAsync(ct);

        // Her satırın tüketimi için bir öncekine ihtiyaç var: sayfanın son satırının öncesini de
        // görebilmek için bir fazla (pageSize + 1) okuyoruz.
        var rows = await query
            .OrderByDescending(x => x.ReadAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToListAsync(ct);

        var items = new List<MeterReadingResponse>();

        for (var i = 0; i < Math.Min(pageSize, rows.Count); i++)
        {
            var current = rows[i];
            var previous = i + 1 < rows.Count ? rows[i + 1] : null;   // azalan sırada bir sonraki = zamanca önceki

            items.Add(new MeterReadingResponse(
                current.Id, current.MeterId, current.ConsumptionPointId, current.Value, current.ReadAt,
                previous?.Value,
                previous is null ? null : MeterReading.Consumption(previous.Value, current.Value, multiplier.Value),
                current.ReadByUserId));
        }

        return Ok(new MeterReadingPage(items, page, pageSize, total));
    }
}

public sealed record MeterReadingPage(IReadOnlyList<MeterReadingResponse> Items, int Page, int PageSize, int Total);
