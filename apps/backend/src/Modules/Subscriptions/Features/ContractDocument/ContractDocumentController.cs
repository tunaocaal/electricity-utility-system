using System.Text;
using Kcetas.Auth.Contracts;
using Kcetas.Documents.Contracts;
using Kcetas.Locations.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Contract = Kcetas.Subscriptions.Domain.ContractDocument;

namespace Kcetas.Subscriptions.Features.ContractDocument;

public sealed record ContractDocumentResponse(Guid DocumentId, string FileName, string DownloadUrl);

// POST /subscriptions/{id}/contract-document -> generates the contract document and archives it in documents
// (ABN-REQ-05). Every call is a new document: as the contract changes (deposit paid, activated) it is kept which
// version was handed out. The document contains the national id / tax number: only roles with personal data rights
// can generate and download it.
[ApiController]
[Route("subscriptions/{id:guid}/contract-document")]
[Authorize]
public class ContractDocumentController(SubscriptionsDbContext db, IDistricts districts, IDocuments documents, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ContractDocumentResponse>(201)]
    public async Task<IActionResult> Generate(Guid id, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();
        if (!AuthRoles.CanViewPersonalData(User)) return Forbid();

        var subscription = await db.Subscriptions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (subscription is null) return NotFound();

        var subscriber = await db.Subscribers.AsNoTracking().FirstAsync(x => x.Id == subscription.SubscriberId, ct);
        var point = await db.ConsumptionPoints.AsNoTracking().FirstAsync(x => x.Id == subscription.ConsumptionPointId, ct);
        var district = await districts.FindAsync(point.DistrictId, ct);

        var text = Contract.Render(new Contract.Data(subscription, subscriber, point, district?.Name ?? "-", clock.GetUtcNow()));
        var fileName = Contract.FileName(subscription);

        var documentId = await documents.StoreAsync(new NewDocument(
            DocumentOwnerType.Subscription, subscription.Id, DocumentKind.Contract,
            fileName, "text/plain", Encoding.UTF8.GetBytes(text), userId), ct);

        var url = $"/documents/{documentId}/content";
        return Created(url, new ContractDocumentResponse(documentId, fileName, url));
    }
}
