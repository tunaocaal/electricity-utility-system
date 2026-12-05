using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Contracts;
using Kcetas.Complaints.Domain;
using Kcetas.Complaints.Infrastructure.Persistence;
using Kcetas.Meters.Contracts;
using Kcetas.Notifications.Contracts;
using Kcetas.Settings.Contracts;
using Kcetas.Subscriptions.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Complaints.Features;

public sealed record CreateComplaintRequest(
    [Required] ComplaintType? Type,
    [Required] ComplaintChannel? Channel,
    [Required] Guid? SubscriberId,
    Guid? SubscriptionId,
    Guid? InvoiceId,
    Guid? ReadingId,
    [Required, MaxLength(Complaint.DescriptionMaxLength)] string Description);

public sealed record CloseComplaintRequest([Required] bool? Accepted, [Required, MaxLength(Complaint.ResolutionMaxLength)] string Resolution);

public sealed record ComplaintResponse(
    Guid Id, long Number, ComplaintType Type, ComplaintChannel Channel, ComplaintStatus Status,
    Guid SubscriberId, Guid? SubscriptionId, Guid? InvoiceId, Guid? ReadingId, string Description,
    DateOnly DueDate, bool IsOverdue, Guid? AssignedToUserId, string? Resolution,
    DateTimeOffset CreatedAt, Guid CreatedByUserId, DateTimeOffset? ResolvedAt, Guid? ResolvedByUserId)
{
    public static ComplaintResponse From(Complaint c, DateOnly today) =>
        new(c.Id, c.Number, c.Type, c.Channel, c.Status, c.SubscriberId, c.SubscriptionId, c.InvoiceId, c.ReadingId, c.Description,
            c.DueDate, c.IsOverdue(today), c.AssignedToUserId, c.Resolution, c.CreatedAt, c.CreatedByUserId, c.ResolvedAt, c.ResolvedByUserId);
}

// Objection / complaint records.
//   POST /complaints                  record (customer representative, billing specialist)
//   GET  /complaints?status=&type=&subscriberId=&overdue=
//   GET  /complaints/{id}
//   POST /complaints/{id}/review      start the review
//   POST /complaints/{id}/close       { accepted, resolution } -> mandatory notice to the subscriber
[ApiController]
[Route("complaints")]
[Authorize(Policy = AuthPolicies.ViewComplaints)]
public class ComplaintsController(
    ComplaintsDbContext db,
    ISubscriberContacts subscribers,
    ISubscriptionsForBilling subscriptions,
    IInvoiceLookup invoices,
    IMeterReadings readings,
    INotifier notifier,
    ISystemParameters parameters,
    TimeProvider clock) : ControllerBase
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    [HttpPost]
    [Authorize(Policy = AuthPolicies.ManageComplaints)]
    [ProducesResponseType<ComplaintResponse>(201)]
    public async Task<IActionResult> Create(CreateComplaintRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var subscriberId = request.SubscriberId!.Value;
        if (await subscribers.FindAsync(subscriberId, ct) is null) return NotFound("Subscriber not found.");

        var subscriptionId = request.SubscriptionId;

        if (subscriptionId is { } sid && (await subscriptions.FindAsync(sid, ct))?.SubscriberId != subscriberId)
        {
            ModelState.AddModelError(nameof(request.SubscriptionId), "The subscription does not belong to this subscriber.");
        }

        if (request.Type == ComplaintType.InvoiceObjection && request.InvoiceId is { } iid)
        {
            var invoice = await invoices.FindAsync(iid, ct);
            if (invoice is null || invoice.SubscriberId != subscriberId)
                ModelState.AddModelError(nameof(request.InvoiceId), "The invoice does not belong to this subscriber.");
            else if (invoice.Status == "Cancelled")
                ModelState.AddModelError(nameof(request.InvoiceId), "A cancelled invoice cannot be objected to.");
            else
                subscriptionId ??= invoice.SubscriptionId;
        }

        if (request.Type == ComplaintType.ReadingObjection && request.ReadingId is { } rid && await readings.FindAsync(rid, ct) is null)
        {
            ModelState.AddModelError(nameof(request.ReadingId), "Reading not found.");
        }

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        Complaint complaint;
        try
        {
            complaint = Complaint.Create(request.Type!.Value, request.Channel!.Value, subscriberId, subscriptionId,
                request.InvoiceId, request.ReadingId, request.Description, (await parameters.GetAsync(ct)).ComplaintResponseDays,
                userId, clock.GetUtcNow());
        }
        catch (ArgumentException e)
        {
            ModelState.AddModelError(e.ParamName ?? nameof(request), e.Message);
            return ValidationProblem(ModelState);
        }

        db.Complaints.Add(complaint);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("There is already an open objection for this invoice or reading.");
        }

        return CreatedAtAction(nameof(Get), new { id = complaint.Id }, ComplaintResponse.From(complaint, Today));
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ComplaintStatus? status,
        [FromQuery] ComplaintType? type,
        [FromQuery] Guid? subscriberId,
        [FromQuery] bool? overdue,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var today = Today;
        var query = db.Complaints.AsNoTracking();

        if (status is not null) query = query.Where(x => x.Status == status);
        if (type is not null) query = query.Where(x => x.Type == type);
        if (subscriberId is not null) query = query.Where(x => x.SubscriberId == subscriberId);
        if (overdue == true)
            query = query.Where(x => (x.Status == ComplaintStatus.Open || x.Status == ComplaintStatus.InReview) && x.DueDate < today);

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.DueDate).ThenBy(x => x.Number)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return Ok(new { items = items.Select(x => ComplaintResponse.From(x, today)), page, pageSize, total });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        await db.Complaints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is { } c
            ? Ok(ComplaintResponse.From(c, Today))
            : NotFound();

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = AuthPolicies.ManageComplaints)]
    public async Task<IActionResult> Review(Guid id, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var complaint = await db.Complaints.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (complaint is null) return NotFound();
        if (complaint.IsClosed) return Conflict($"The complaint is already {complaint.Status}.");

        complaint.StartReview(userId);
        await db.SaveChangesAsync(ct);

        return Ok(ComplaintResponse.From(complaint, Today));
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = AuthPolicies.ManageComplaints)]
    public async Task<IActionResult> Close(Guid id, CloseComplaintRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var complaint = await db.Complaints.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (complaint is null) return NotFound();
        if (complaint.IsClosed) return Conflict($"The complaint is already {complaint.Status}.");

        complaint.Close(request.Accepted!.Value, request.Resolution, userId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);

        // The outcome is sent to the subscriber (mandatory notice). The resolution text is not put in the SMS: it may be personal/long.
        var result = complaint.Status == ComplaintStatus.Resolved ? "haklı bulunmuştur" : "incelenmiş ve reddedilmiştir";
        await notifier.NotifyAsync(new NotificationRequest(complaint.SubscriberId, NotificationKind.ComplaintResolved, complaint.Id,
            string.Create(Tr, $"{complaint.Number} numaralı başvurunuz {result}. Ayrıntı için çağrı merkezimizi arayabilirsiniz."),
            Mandatory: true), ct);

        return Ok(ComplaintResponse.From(complaint, Today));
    }
}
