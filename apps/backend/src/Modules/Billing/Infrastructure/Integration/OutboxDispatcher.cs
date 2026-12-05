using Kcetas.Settings.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kcetas.Billing.Infrastructure.Integration;

// Zamanı gelmiş bekleyen outbox mesajlarını gönderir ve sonucu işler.
public sealed class OutboxDispatcher(
    BillingDbContext db,
    IIntegrationClient client,
    ISystemParameters parameters,
    TimeProvider clock,
    ILogger<OutboxDispatcher> logger)
{
    public const int BatchSize = 20;

    // Dönüş: işlenen mesaj sayısı.
    public async Task<int> DispatchDueAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var maxAttempts = (await parameters.GetAsync(ct)).OutboxMaxAttempts;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // FOR UPDATE SKIP LOCKED: API birden fazla kopya çalışırsa (ya da işçi + elle tetikleme aynı anda)
        // her mesajı tek bir işçi alır; diğeri kilitli satırları atlayıp sıradakine geçer, kimse beklemez.
        // Not: kilit gönderim boyunca tutuluyor; mock için sorun değil, gerçek ve yavaş bir dış serviste
        // "önce durumu 'gönderiliyor' yap, kilidi bırak, sonra gönder" yaklaşımı daha uygun olur.
        var batch = await db.Outbox
            .FromSql($"""
                SELECT * FROM billing.integration_outbox
                WHERE status = 'Pending' AND next_attempt_at <= {now}
                ORDER BY created_at
                LIMIT {BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct);

        foreach (var message in batch)
        {
            IntegrationResult result;

            try
            {
                result = await client.SendAsync(
                    new IntegrationRequest(message.Target, message.Kind, message.IdempotencyKey, message.CorrelationId, message.Payload), ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // Beklenmeyen hata (ağ koptu vs.): geçici say, tekrar denensin.
                result = IntegrationResult.Fail("EXCEPTION", e.Message, transient: true);
            }

            var invoice = message is { IsGib: true, Kind: OutboxMessageKind.InvoiceIssued }
                ? await db.Invoices.FirstAsync(x => x.Id == message.InvoiceId, ct)
                : null;

            if (result.Success)
            {
                message.MarkSent(result.Reference!, now);
                invoice?.MarkSentToGib(result.Reference!);
            }
            else
            {
                message.MarkFailed(result.ErrorCode ?? "UNKNOWN", result.ErrorMessage ?? "", result.Transient, now, maxAttempts);

                if (message.Status == OutboxStatus.ManualIntervention)
                {
                    invoice?.MarkGibFailed();
                    logger.LogWarning("Outbox {Id} ({Target}) needs manual intervention: {Code} {Message} correlation={CorrelationId}",
                        message.Id, message.Target, message.LastErrorCode, message.LastErrorMessage, message.CorrelationId);
                }
            }
        }

        // Mesaj durumu + fatura durumu tek transaction.
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return batch.Count;
    }
}
