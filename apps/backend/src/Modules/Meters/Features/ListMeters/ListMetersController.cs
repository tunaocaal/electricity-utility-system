using System.ComponentModel.DataAnnotations;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.ListMeters;

// GET /meters?status=InStock&page=1&pageSize=20 -> en yeniden eskiye sayaçlar, sayfa sayfa.
[ApiController]
[Route("meters")]
[Authorize]
public class ListMetersController(MetersDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<MeterPage>(200)]
    public async Task<IActionResult> List(
        [FromQuery] MeterStatus? status,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Meters.AsNoTracking();

        // Filtre verildiyse WHERE ekle; verilmediyse hepsi.
        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            // Id'ler zamana göre sıralı (Guid v7): en yeni en üstte.
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new MeterPage(items.Select(MeterResponse.From).ToList(), page, pageSize, total));
    }
}

public sealed record MeterPage(IReadOnlyList<MeterResponse> Items, int Page, int PageSize, int Total);
