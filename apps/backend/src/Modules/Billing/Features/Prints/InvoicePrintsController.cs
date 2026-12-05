using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Features.Prints;

public sealed record PrintInvoiceRequest(
    [Required] PrintFormat? Format,
    [Required] DeliveryChannel? DeliveryChannel,
    [Required, MaxLength(InvoicePrint.DeviceIdMaxLength)] string DeviceId,
    [MaxLength(InvoicePrint.ReasonMaxLength)] string? Reason,
    // When it was printed on the device (if it works offline and sends later); now when omitted.
    DateTimeOffset? PrintedAt);

public sealed record InvoicePrintResponse(
    Guid Id, Guid InvoiceId, int CopyNumber, PrintFormat Format, DeliveryChannel DeliveryChannel, string DeviceId,
    string? Reason, DateTimeOffset PrintedAt, Guid PrintedByUserId, string? Content, string? DocumentPath);

// POST /invoices/{id}/prints  -> print (thermal text or mock PDF path) and log it
//   GET  /invoices/{id}/prints  -> print history
[ApiController]
[Route("invoices/{id:guid}/prints")]
[Authorize]
public class InvoicePrintsController(BillingDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Print(Guid id, PrintInvoiceRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var invoice = await db.Invoices.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (invoice is null) return NotFound();

        if (invoice.Status != InvoiceStatus.Approved)
        {
            return Conflict("Only an approved invoice can be printed.");
        }

        var previous = await db.InvoicePrints.CountAsync(x => x.InvoiceId == id, ct);

        if (previous > 0 && string.IsNullOrWhiteSpace(request.Reason))
        {
            ModelState.AddModelError(nameof(request.Reason), $"This invoice was printed {previous} time(s) before; a reason is required.");
            return ValidationProblem(ModelState);
        }

        var now = clock.GetUtcNow();
        var print = InvoicePrint.Create(invoice, previous, request.Format!.Value, request.DeliveryChannel!.Value,
            request.DeviceId, request.Reason, request.PrintedAt ?? now, userId, now);

        db.InvoicePrints.Add(print);
        await db.SaveChangesAsync(ct);

        // Real PDF generation is out of the MVP scope (6.3): a mock path is returned.
        var content = print.Format == PrintFormat.Thermal ? InvoicePrint.RenderThermal(invoice, print.CopyNumber) : null;
        var path = print.Format == PrintFormat.Pdf ? $"mock://invoices/{invoice.Number}-{print.CopyNumber}.pdf" : null;

        return Created($"/invoices/{id}/prints", ToResponse(print, content, path));
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid id, CancellationToken ct)
    {
        var prints = await db.InvoicePrints.AsNoTracking().Where(x => x.InvoiceId == id).OrderBy(x => x.CopyNumber).ToListAsync(ct);
        return Ok(prints.Select(p => ToResponse(p, null, null)));
    }

    private static InvoicePrintResponse ToResponse(InvoicePrint p, string? content, string? path) => new(
        p.Id, p.InvoiceId, p.CopyNumber, p.Format, p.DeliveryChannel, p.DeviceId, p.Reason, p.PrintedAt, p.PrintedByUserId, content, path);
}
