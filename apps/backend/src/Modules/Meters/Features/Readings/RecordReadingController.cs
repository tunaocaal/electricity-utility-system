using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Kcetas.Meters.Features.Readings;

// Okunduysa:   { "type": "Periodic", "value": 1234.5 }
// Okunamadıysa: { "unreadableReason": "PremisesLocked", "note": "..." }
public sealed record RecordReadingRequest(
    ReadingType Type = ReadingType.Periodic,
    ReadingSource Source = ReadingSource.Manual,
    [Range(0, (double)MeterReading.MaxValue)] decimal? Value = null,
    UnreadableReason? UnreadableReason = null,
    [MaxLength(MeterReading.NoteMaxLength)] string? Note = null,
    // Saha cihazındaki okuma anı; verilmezse "şimdi".
    DateTimeOffset? ReadAt = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Value is null == UnreadableReason is null)
            yield return new("Give either a value or an unreadable reason.", [nameof(Value), nameof(UnreadableReason)]);

        if (UnreadableReason == Domain.UnreadableReason.Other && string.IsNullOrWhiteSpace(Note))
            yield return new("A note is required when the reason is Other.", [nameof(Note)]);

        // Son / kesme / değişim okumaları anomali kontrolünden muaf; serbestçe seçilebilseler herkes
        // tipi değiştirip onay adımını atlayabilirdi. Bu tipler kendi iş akışlarından (iş emirleri) gelecek.
        if (Type is not (ReadingType.Periodic or ReadingType.Initial))
            yield return new("This reading type can only be recorded by its work order.", [nameof(Type)]);

        if (UnreadableReason is not null && Type != ReadingType.Periodic)
            yield return new("Only a periodic reading can be unreadable.", [nameof(Type)]);
    }
}

// POST /meters/{id}/readings -> takılı sayaçtan okuma. Anomali varsa "doğrulama bekliyor" olur.
// Kurallar ReadingRecorder'da (toplu senkronizasyon da aynısını kullanır).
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
