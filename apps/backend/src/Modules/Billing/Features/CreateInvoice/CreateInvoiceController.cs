using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kcetas.Billing.Features.CreateInvoice;

public sealed record CreateInvoiceRequest([Required] Guid? SubscriptionId);

// POST /invoices { subscriptionId } -> sözleşmenin bir sonraki dönem faturasını hesapla ("hesaplandı").
// Kurallar InvoiceFactory'de (kapanış faturası da aynısını kullanır).
[ApiController]
[Route("invoices")]
[Authorize]
public class CreateInvoiceController(InvoiceFactory factory) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<InvoiceResponse>(201)]
    public async Task<IActionResult> Create(CreateInvoiceRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var result = await factory.CreateAsync(request.SubscriptionId!.Value, userId, until: null, ct);

        if (result.Failure == InvoiceFailure.SubscriptionNotFound)
        {
            ModelState.AddModelError(nameof(request.SubscriptionId), result.Message!);
            return ValidationProblem(ModelState);
        }

        if (result.Invoice is null)
        {
            return Conflict(result.Message);
        }

        return Created($"/invoices/{result.Invoice.Id}", InvoiceResponse.From(result.Invoice));
    }
}
