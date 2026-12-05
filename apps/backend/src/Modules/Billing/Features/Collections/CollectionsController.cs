using Kcetas.Settings.Contracts;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Kcetas.Notifications.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Billing.Features.Collections;

public sealed record RecordPaymentRequest(
    [Range(0.01, 100_000_000)] decimal Amount,
    [Required] PaymentChannel? Channel,
    [Required, MaxLength(Payment.ReferenceMaxLength)] string Reference,
    DateTimeOffset? PaidAt);

public sealed record PaymentResponse(Guid Id, Guid InvoiceId, decimal Amount, PaymentChannel Channel, string Reference, DateTimeOffset PaidAt);

// Payments and debt tracking:
//   POST /invoices/{id}/payments          -> record a payment (mock collection; Admin, billing specialist)
//   GET  /invoices/{id}/payments
//   GET  /subscriptions/{id}/debt          -> debt status (can it be disconnected?)
//   POST /collections/overdue-check        -> disconnection warning for invoices past their due date (billing specialist)
[ApiController]
[Authorize]
public class CollectionsController(BillingDbContext db, IDebts debts, INotifier notifier, ISystemParameters parameters, TimeProvider clock) : ControllerBase
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    // A payment settles debt and unblocks the reconnection work order (SAH-04): only users with the payment right.
    [HttpPost("invoices/{id:guid}/payments")]
    [Authorize(Policy = AuthPolicies.RecordPayments)]
    public async Task<IActionResult> RecordPayment(Guid id, RecordPaymentRequest request, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(x => x.Payments).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (invoice is null) return NotFound();

        if (invoice.Status != InvoiceStatus.Approved)
        {
            return Conflict($"Only an approved invoice can be paid (status: {invoice.Status}).");
        }

        if (request.Amount > invoice.Remaining)
        {
            ModelState.AddModelError(nameof(request.Amount),
                $"The amount is more than the remaining debt ({invoice.Remaining.ToString("0.00", CultureInfo.InvariantCulture)}).");
            return ValidationProblem(ModelState);
        }

        var now = clock.GetUtcNow();
        var payment = invoice.RecordPayment(request.Amount, request.Channel!.Value, request.Reference, request.PaidAt ?? now, User.GetUserId(), now);
        db.Payments.Add(payment);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This payment reference has already been recorded.");
        }

        if (invoice.PaymentStatus == PaymentStatus.Paid)
        {
            await notifier.NotifyAsync(new NotificationRequest(invoice.SubscriberId, NotificationKind.PaymentReceived, invoice.Id,
                $"{invoice.Number} numaralı faturanızın ödemesi alınmıştır. Teşekkür ederiz.", Mandatory: false), ct);
        }

        return Created($"/invoices/{id}/payments", new PaymentResponse(payment.Id, payment.InvoiceId, payment.Amount, payment.Channel, payment.Reference, payment.PaidAt));
    }

    [HttpGet("invoices/{id:guid}/payments")]
    public async Task<IActionResult> ListPayments(Guid id, CancellationToken ct)
    {
        var items = await db.Payments.AsNoTracking().Where(x => x.InvoiceId == id).OrderBy(x => x.PaidAt)
            .Select(p => new PaymentResponse(p.Id, p.InvoiceId, p.Amount, p.Channel, p.Reference, p.PaidAt))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("subscriptions/{id:guid}/debt")]
    public async Task<IActionResult> Debt(Guid id, CancellationToken ct) => Ok(await debts.GetAsync(id, ct));

    // Requirement 5.3: a second notice / disconnection warning for invoices past their due date and not
    // collected. The warning time is written to the invoice; the waiting period (5 business days) starts there.
    // Safe to run again: an invoice that already got a warning does not get a second one. (In real life this runs
    // as a daily scheduled job.)
    [HttpPost("collections/overdue-check")]
    [Authorize(Policy = AuthPolicies.ManageInvoices)]
    public async Task<IActionResult> OverdueCheck(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        var overdue = await db.Invoices
            .Where(x => x.Status == InvoiceStatus.Approved && x.PaymentStatus != PaymentStatus.Paid
                        && x.DueDate < today && x.DisconnectionWarningSentAt == null)
            .OrderBy(x => x.DueDate)
            .Take(500)
            .ToListAsync(ct);

        var warned = 0;
        var waitDays = (await parameters.GetAsync(ct)).DisconnectionWaitBusinessDays;

        foreach (var invoice in overdue)
        {
            var allowedFrom = BillingRules.AddBusinessDays(today, waitDays);
            // The Turkish text sent to the subscriber uses Turkish formatting ("499,96 TL"); the API's English error messages are culture-independent.
            var message = string.Create(TurkishCulture,
                $"{invoice.Number} numaralı, {invoice.Remaining:0.00} TL tutarlı faturanızın son ödeme tarihi ({invoice.DueDate:dd.MM.yyyy}) geçmiştir. " +
                $"{allowedFrom:dd.MM.yyyy} tarihine kadar ödenmezse elektriğiniz kesilebilir.");

            // Notify first (idempotent), then mark: if saving the mark fails, running again does not send the SMS twice.
            await notifier.NotifyAsync(new NotificationRequest(invoice.SubscriberId, NotificationKind.DisconnectionWarning, invoice.Id, message, Mandatory: true), ct);

            invoice.MarkDisconnectionWarningSent(now);
            warned++;
        }

        await db.SaveChangesAsync(ct);

        return Ok(new { Warned = warned });
    }
}
