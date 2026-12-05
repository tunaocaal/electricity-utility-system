using System.ComponentModel.DataAnnotations;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.Readings;

// GET /meters/{id}/readings?status=PendingReview&page=1&pageSize=20 -> readings newest first.
// Consumption is calculated and stored when the reading is taken, so there is no calculation here,
// only reading.
[ApiController]
[Route("meters/{id:guid}/readings")]
[Authorize]
public class ListReadingsController(MetersDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<MeterReadingPage>(200)]
    public async Task<IActionResult> List(
        Guid id,
        [FromQuery] ReadingStatus? status,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!await db.Meters.AnyAsync(x => x.Id == id, ct))
        {
            return NotFound();
        }

        var query = db.MeterReadings.AsNoTracking().Where(x => x.MeterId == id);

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.ReadAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new MeterReadingPage(items.Select(MeterReadingResponse.From).ToList(), page, pageSize, total));
    }
}

public sealed record MeterReadingPage(IReadOnlyList<MeterReadingResponse> Items, int Page, int PageSize, int Total);
