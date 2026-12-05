using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Integration;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Kcetas.Billing.Features.Integration;

public sealed record OutboxMessageResponse(
    Guid Id, Guid InvoiceId, IntegrationTarget Target, OutboxMessageKind Kind, OutboxStatus Status,
    int AttemptCount, DateTimeOffset NextAttemptAt, DateTimeOffset? LastAttemptAt,
    string? LastErrorCode, string? LastErrorMessage, string? ExternalReference, Guid CorrelationId,
    DateTimeOffset CreatedAt, DateTimeOffset? SentAt)
{
    public static OutboxMessageResponse From(OutboxMessage m) => new(
        m.Id, m.InvoiceId, m.Target, m.Kind, m.Status, m.AttemptCount, m.NextAttemptAt, m.LastAttemptAt,
        m.LastErrorCode, m.LastErrorMessage, m.ExternalReference, m.CorrelationId, m.CreatedAt, m.SentAt);
}

public sealed record MockScenarioRequest([Required] MockScenario? Scenario);

// Entegrasyon izleme (gereksinim 2.1: Admin, entegrasyon/BT yöneticisi):
//   GET  /integrations/outbox?status=&target=&invoiceId=
//   POST /integrations/outbox/{id}/retry   -> manuel müdahale bekleyeni baştan dene
//   POST /integrations/outbox/dispatch     -> işçiyi beklemeden şimdi gönder
//   POST /integrations/mock/scenario       -> mock GİB davranışı (sadece Development)
[ApiController]
[Route("integrations")]
[Authorize(Policy = AuthPolicies.ManageIntegrations)]
public class OutboxController(
    BillingDbContext db,
    OutboxDispatcher dispatcher,
    MockIntegrationClient mock,
    IWebHostEnvironment environment,
    TimeProvider clock) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet("outbox")]
    public async Task<IActionResult> List(
        [FromQuery] OutboxStatus? status,
        [FromQuery] IntegrationTarget? target,
        [FromQuery] Guid? invoiceId,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Outbox.AsNoTracking();

        if (status is not null) query = query.Where(x => x.Status == status);
        if (target is not null) query = query.Where(x => x.Target == target);
        if (invoiceId is not null) query = query.Where(x => x.InvoiceId == invoiceId);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Ok(new { Items = items.Select(OutboxMessageResponse.From), Page = page, PageSize = pageSize, Total = total });
    }

    [HttpPost("outbox/{id:guid}/retry")]
    public async Task<IActionResult> Retry(Guid id, CancellationToken ct)
    {
        var message = await db.Outbox.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (message is null) return NotFound();

        if (message.Status != OutboxStatus.ManualIntervention)
        {
            return Conflict($"Only a message waiting for manual intervention can be retried (status: {message.Status}).");
        }

        message.Requeue(clock.GetUtcNow());

        if (message is { IsGib: true, Kind: OutboxMessageKind.InvoiceIssued })
        {
            var invoice = await db.Invoices.FirstAsync(x => x.Id == message.InvoiceId, ct);
            invoice.MarkGibPendingAgain();
        }

        await db.SaveChangesAsync(ct);

        return Ok(OutboxMessageResponse.From(message));
    }

    [HttpPost("outbox/dispatch")]
    public async Task<IActionResult> Dispatch(CancellationToken ct)
    {
        var processed = await dispatcher.DispatchDueAsync(ct);
        return Ok(new { Processed = processed });
    }

    [HttpPost("mock/scenario")]
    public IActionResult SetMockScenario(MockScenarioRequest request)
    {
        // Üretimde mock'un davranışını değiştiren bir uç olmamalı.
        if (!environment.IsDevelopment()) return NotFound();

        mock.Scenario = request.Scenario!.Value;
        return Ok(new { Scenario = mock.Scenario });
    }
}
