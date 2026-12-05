using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Domain;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.Readings;

public sealed record RejectReadingRequest([Required, MaxLength(300)] string Reason);

// Anomalili okumanın doğrulanması (sadece Admin; roller genişleyince faturalama uzmanı da):
//   POST /meters/{id}/readings/{readingId}/approve
//   POST /meters/{id}/readings/{readingId}/reject   { "reason": "..." }
[ApiController]
[Route("meters/{id:guid}/readings/{readingId:guid}")]
[Authorize(Roles = AuthRoles.Admin)]
public class ReviewReadingController(MetersDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost("approve")]
    public Task<IActionResult> Approve(Guid id, Guid readingId, CancellationToken ct) =>
        Review(id, readingId, (r, user, now) => r.Approve(user, now), ct);

    [HttpPost("reject")]
    public Task<IActionResult> Reject(Guid id, Guid readingId, RejectReadingRequest request, CancellationToken ct) =>
        Review(id, readingId, (r, user, now) => r.Reject(user, request.Reason, now), ct);

    private async Task<IActionResult> Review(
        Guid meterId, Guid readingId, Action<MeterReading, Guid, DateTimeOffset> review, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var reading = await db.MeterReadings.FirstOrDefaultAsync(x => x.Id == readingId && x.MeterId == meterId, ct);

        if (reading is null)
        {
            return NotFound();
        }

        try
        {
            review(reading, userId, clock.GetUtcNow());
        }
        catch (InvalidOperationException e)
        {
            return Conflict(e.Message);
        }

        await db.SaveChangesAsync(ct);

        return Ok(MeterReadingResponse.From(reading));
    }
}
