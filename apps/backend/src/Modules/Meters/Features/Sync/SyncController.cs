using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Features.Readings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Kcetas.Meters.Features.Sync;

// A single reading from the field device's offline queue. ClientId is generated on the device (Guid) and stored with the reading.
public sealed record SyncReadingItem(
    [Required] Guid? ClientId,
    [Required] Guid? MeterId,
    // MVC must not validate INSIDE this object: one bad reading would reject the whole batch
    // with 400. The controller validates each reading itself and counts only that reading as
    // "Rejected".
    [Required, ValidateNever] RecordReadingRequest? Reading);

public sealed record SyncReadingsRequest([Required, MinLength(1), MaxLength(SyncController.MaxItems)] IReadOnlyList<SyncReadingItem> Items);

// Created / Duplicate: it is on the server, the device can delete it from its queue. Rejected: must not be resent before it is fixed.
public sealed record SyncItemResult(Guid ClientId, string Status, Guid? ReadingId, string? Message, IReadOnlyDictionary<string, string[]>? Errors);

// POST /sync/readings -> the field device sends its queued readings in one batch (SAH-REQ-05).
// || Idempotent: if the device misses the response and sends the same batch again, readings already recorded return
// "Duplicate" and no new record is created. Each reading is processed on its own: if one is rejected the others
// are still recorded. Readings of the same meter are processed in order (by read time) so "previous reading" is right.
[ApiController]
[Route("sync/readings")]
[Authorize]
public class SyncController(ReadingRecorder recorder) : ControllerBase
{
    public const int MaxItems = 200;

    [HttpPost]
    [ProducesResponseType<IReadOnlyList<SyncItemResult>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Sync(SyncReadingsRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var results = new List<SyncItemResult>();

        foreach (var item in request.Items.OrderBy(i => i.Reading?.ReadAt ?? DateTimeOffset.MaxValue))
        {
            var clientId = item.ClientId!.Value;

            // Each item's own validation (including cross-field rules): MVC validated only the outer list.
            var validation = new List<ValidationResult>();
            if (!Validator.TryValidateObject(item.Reading!, new ValidationContext(item.Reading!), validation, validateAllProperties: true))
            {
                results.Add(new SyncItemResult(clientId, "Rejected", null, "Invalid reading.",
                    validation.SelectMany(v => v.MemberNames.DefaultIfEmpty("").Select(m => (m, v.ErrorMessage ?? "")))
                        .GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.Select(x => x.Item2).ToArray())));
                continue;
            }

            var outcome = await recorder.RecordAsync(item.MeterId!.Value, item.Reading!, clientId, userId, ct);

            results.Add(outcome.Status switch
            {
                RecordStatus.Created => new SyncItemResult(clientId, "Created", outcome.Reading!.Id, null, null),
                RecordStatus.Duplicate => new SyncItemResult(clientId, "Duplicate", outcome.Reading!.Id, null, null),
                _ => new SyncItemResult(clientId, "Rejected", null, outcome.Message, outcome.Errors)
            });
        }

        return Ok(results);
    }
}
