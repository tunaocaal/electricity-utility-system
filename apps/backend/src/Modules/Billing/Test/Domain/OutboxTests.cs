using Kcetas.Billing.Domain;
using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Tests.Domain;

public class OutboxTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly TariffRate Tariff =
        TariffRate.Create(ConsumerGroup.Residential, new DateOnly(2026, 1, 1), 1.80m, 0.95m, 0.01m, 0.20m, Guid.Empty, Now);

    private static Invoice Approved(bool corporate)
    {
        var subject = new InvoiceSubject(Guid.CreateVersion7(), 100001, Guid.CreateVersion7(), "X", Guid.CreateVersion7(), "1000000001", corporate);
        var invoice = Invoice.Create(subject, Now.AddDays(-30), Now, 150m, [Guid.CreateVersion7()], Tariff, [], new DateOnly(2026, 12, 5), 15, Guid.Empty, Now);
        invoice.Approve(Guid.CreateVersion7(), Now);
        return invoice;
    }

    private static OutboxMessage Message() =>
        OutboxMessage.Create(Guid.CreateVersion7(), IntegrationTarget.GibEArchive, OutboxMessageKind.InvoiceIssued, "{}", Now);

    [Fact]
    public void Approval_queues_e_archive_for_individuals_and_e_invoice_for_companies_plus_erp()
    {
        Assert.Equal([IntegrationTarget.GibEArchive, IntegrationTarget.Erp], InvoiceOutbox.ForApproval(Approved(false), Now).Select(m => m.Target));
        Assert.Equal([IntegrationTarget.GibEInvoice, IntegrationTarget.Erp], InvoiceOutbox.ForApproval(Approved(true), Now).Select(m => m.Target));
    }

    [Fact]
    public void The_payload_carries_no_personal_ids()
    {
        var payload = InvoiceOutbox.ForApproval(Approved(false), Now)[0].Payload;

        Assert.DoesNotContain("nationalId", payload, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"total\":499.96", payload);
    }

    [Fact]
    public void The_idempotency_key_is_invoice_target_and_kind()
    {
        var invoice = Approved(false);
        var m = InvoiceOutbox.ForApproval(invoice, Now)[0];

        Assert.Equal($"{invoice.Id:N}:GibEArchive:InvoiceIssued", m.IdempotencyKey);
    }

    [Fact]
    public void Transient_failures_back_off_exponentially_then_need_a_person()
    {
        var m = Message();

        m.MarkFailed("TIMEOUT", "x", transient: true, Now);
        Assert.Equal(Now.AddSeconds(10), m.NextAttemptAt);
        m.MarkFailed("TIMEOUT", "x", transient: true, Now);
        Assert.Equal(Now.AddSeconds(20), m.NextAttemptAt);
        m.MarkFailed("TIMEOUT", "x", transient: true, Now);
        m.MarkFailed("TIMEOUT", "x", transient: true, Now);
        Assert.Equal(OutboxStatus.Pending, m.Status);

        m.MarkFailed("TIMEOUT", "x", transient: true, Now);   // 5. deneme
        Assert.Equal(OutboxStatus.ManualIntervention, m.Status);
    }

    [Fact]
    public void A_permanent_failure_needs_a_person_right_away()
    {
        var m = Message();

        m.MarkFailed("SCHEMA_ERROR", "x", transient: false, Now);

        Assert.Equal(OutboxStatus.ManualIntervention, m.Status);
        Assert.Equal(1, m.AttemptCount);
    }

    [Fact]
    public void Requeue_starts_over()
    {
        var m = Message();
        m.MarkFailed("SCHEMA_ERROR", "x", transient: false, Now);

        m.Requeue(Now);

        Assert.Equal(OutboxStatus.Pending, m.Status);
        Assert.Equal(0, m.AttemptCount);
    }

    [Fact]
    public void Cancelling_skips_unsent_and_notifies_sent_targets()
    {
        var invoice = Approved(false);
        var messages = InvoiceOutbox.ForApproval(invoice, Now);
        messages[0].MarkSent("EA-123", Now);          // GİB gönderildi, ERP bekliyor
        invoice.Cancel("İtiraz", Now);

        var created = InvoiceOutbox.ForCancellation(invoice, messages, Now);

        Assert.Single(created);
        Assert.Equal(OutboxMessageKind.InvoiceCancelled, created[0].Kind);
        Assert.Equal(IntegrationTarget.GibEArchive, created[0].Target);
        Assert.Equal(OutboxStatus.Skipped, messages[1].Status);
    }
}
