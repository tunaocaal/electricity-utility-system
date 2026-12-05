using Kcetas.Settings.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kcetas.Billing.Infrastructure.Integration;

// Sends the pending outbox messages that are due and processes the results.
public sealed class OutboxDispatcher(
    BillingDbContext db,
    IIntegrationClient client,
    ISystemParameters parameters,
    TimeProvider clock,
    ILogger<OutboxDispatcher> logger)
{
    public const int BatchSize = 20;

    // Returns: the number of messages processed.
    public async Task<int> DispatchDueAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var maxAttempts = (await parameters.GetAsync(ct)).OutboxMaxAttempts;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // FOR UPDATE SKIP LOCKED: if several copies of the API run (or the worker and a manual trigger at
        // the same time), each message is taken by one worker; the other skips the locked rows and moves
        // on, nobody waits. Note: the lock is held during sending; fine for the mock, but for a real and
        // slow external service "mark as sending, release the lock, then send" is a better approach.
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
                // Unexpected error (network dropped etc.): treat as transient so it is retried.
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

        // Message status + invoice status in one transaction.
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return batch.Count;
    }
}
