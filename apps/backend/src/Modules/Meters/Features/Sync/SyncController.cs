using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Meters.Features.Readings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Kcetas.Meters.Features.Sync;

// Saha cihazının çevrimdışı kuyruğundaki tek okuma. ClientId cihazda üretilir (Guid) ve okumayla birlikte saklanır.
public sealed record SyncReadingItem(
    [Required] Guid? ClientId,
    [Required] Guid? MeterId,
    // MVC bu nesnenin İÇİNİ doğrulamasın: tek bir hatalı okuma bütün paketi 400 ile reddederdi.
    // Her okumayı controller kendisi doğrular ve sadece o okumayı "Rejected" sayar.
    [Required, ValidateNever] RecordReadingRequest? Reading);

public sealed record SyncReadingsRequest([Required, MinLength(1), MaxLength(SyncController.MaxItems)] IReadOnlyList<SyncReadingItem> Items);

// Created / Duplicate: sunucuda var, cihaz kuyruğundan silebilir. Rejected: düzeltilmeden tekrar gönderilmemeli.
public sealed record SyncItemResult(Guid ClientId, string Status, Guid? ReadingId, string? Message, IReadOnlyDictionary<string, string[]>? Errors);

// POST /sync/readings -> saha cihazının biriktirdiği okumaları toplu gönderir (SAH-REQ-05).
//
// Idempotent: cihaz cevabı alamayıp aynı paketi tekrar gönderirse daha önce kaydedilenler "Duplicate" döner,
// yeni kayıt açılmaz. Her okuma kendi başına işlenir: biri reddedilse diğerleri kaydedilir. Aynı sayacın
// okumaları sırayla (okuma anına göre) işlenir ki "önceki okuma" doğru olsun.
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

            // Her öğenin kendi doğrulaması (alanlar arası kurallar dahil): MVC sadece dış listeyi doğruladı.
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
