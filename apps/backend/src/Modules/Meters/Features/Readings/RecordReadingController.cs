using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Kcetas.Meters.Features.Readings;

// Read:       { "type": "Periodic", "value": 1234.5 }
// Unreadable: { "unreadableReason": "PremisesLocked", "note": "..." }
public sealed record RecordReadingRequest(
    ReadingType Type = ReadingType.Periodic,
    ReadingSource Source = ReadingSource.Manual,
    [Range(0, (double)MeterReading.MaxValue)] decimal? Value = null,
    UnreadableReason? UnreadableReason = null,
    [MaxLength(MeterReading.NoteMaxLength)] string? Note = null,
    // When it was read on the field device; "now" when omitted.
    DateTimeOffset? ReadAt = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Value is null == UnreadableReason is null)
            yield return new("Give either a value or an unreadable reason.", [nameof(Value), nameof(UnreadableReason)]);

        if (UnreadableReason == Domain.UnreadableReason.Other && string.IsNullOrWhiteSpace(Note))
            yield return new("A note is required when the reason is Other.", [nameof(Note)]);

        // Final / disconnection / replacement readings skip the anomaly check; if they could be chosen
        // freely, anyone could change the type and skip the review step. These types come from their own
        // workflows (work orders).
        if (Type is not (ReadingType.Periodic or ReadingType.Initial))
            yield return new("This reading type can only be recorded by its work order.", [nameof(Type)]);

        if (UnreadableReason is not null && Type != ReadingType.Periodic)
            yield return new("Only a periodic reading can be unreadable.", [nameof(Type)]);
    }
}

// POST /meters/{id}/readings -> a reading from an installed meter. With an anomaly it becomes
// "pending review". The rules are in ReadingRecorder (batch sync uses the same).
[ApiController]
[Route("meters/{id:guid}/readings")]
[Authorize]
public class RecordReadingController(ReadingRecorder recorder) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<MeterReadingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Record(Guid id, RecordReadingRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var outcome = await recorder.RecordAsync(id, request, clientId: null, userId, ct);

        switch (outcome.Status)
        {
            case RecordStatus.MeterNotFound:
                return NotFound();
            case RecordStatus.Conflict:
                return Conflict(outcome.Message);
            case RecordStatus.Invalid:
                foreach (var (field, messages) in outcome.Errors!)
                    foreach (var message in messages) ModelState.AddModelError(field, message);
                return ValidationProblem(ModelState);
            default:
                return Created($"/meters/{id}/readings/{outcome.Reading!.Id}", MeterReadingResponse.From(outcome.Reading));
        }
    }
}
