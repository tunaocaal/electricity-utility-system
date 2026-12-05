namespace Kcetas.Complaints.Domain;

public enum ComplaintType
{
    InvoiceObjection,    // invoice objection
    ReadingObjection,    // reading (index) objection
    ConsumerComplaint    // general consumer complaint (outage, service, staff...)
}

public enum ComplaintChannel { Phone, Office, Web, Email, Letter }

public enum ComplaintStatus
{
    Open,       // recorded
    InReview,   // being reviewed by someone
    Resolved,   // found justified / resolved
    Rejected    // found unjustified (with the reasoning)
}

// Objection / complaint record (requirement table "itirazlar_sikayetler"). If an invoice objection is
// justified, the correction is done by cancelling and reissuing the invoice (Billing); the decision and
// the reasoning are kept here.
public sealed class Complaint
{
    public const int DescriptionMaxLength = 2000;
    public const int ResolutionMaxLength = 2000;

    private Complaint() { }

    public Guid Id { get; private set; }
    public long Number { get; private set; }
    public ComplaintType Type { get; private set; }
    public ComplaintChannel Channel { get; private set; }
    public ComplaintStatus Status { get; private set; }

    public Guid SubscriberId { get; private set; }
    public Guid? SubscriptionId { get; private set; }
    public Guid? InvoiceId { get; private set; }
    public Guid? ReadingId { get; private set; }

    public string Description { get; private set; } = null!;

    // Last day for the answer (parameter: complaints.response_days).
    public DateOnly DueDate { get; private set; }

    public Guid? AssignedToUserId { get; private set; }
    public string? Resolution { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public Guid? ResolvedByUserId { get; private set; }

    public bool IsClosed => Status is ComplaintStatus.Resolved or ComplaintStatus.Rejected;

    public bool IsOverdue(DateOnly today) => !IsClosed && today > DueDate;

    public static Complaint Create(
        ComplaintType type, ComplaintChannel channel, Guid subscriberId, Guid? subscriptionId, Guid? invoiceId, Guid? readingId,
        string description, int responseDays, Guid userId, DateTimeOffset now)
    {
        if (subscriberId == Guid.Empty) throw new ArgumentException("Subscriber is required.", nameof(subscriberId));
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentOutOfRangeException.ThrowIfLessThan(responseDays, 1);

        var text = description.Trim();
        if (text.Length > DescriptionMaxLength) throw new ArgumentException($"Description can be at most {DescriptionMaxLength} characters.", nameof(description));

        // The subject of an objection is required: which invoice / which reading.
        if (type == ComplaintType.InvoiceObjection && invoiceId is null) throw new ArgumentException("An invoice objection needs the invoice.", nameof(invoiceId));
        if (type == ComplaintType.ReadingObjection && readingId is null) throw new ArgumentException("A reading objection needs the reading.", nameof(readingId));

        return new Complaint
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Channel = channel,
            Status = ComplaintStatus.Open,
            SubscriberId = subscriberId,
            SubscriptionId = subscriptionId,
            InvoiceId = type == ComplaintType.InvoiceObjection ? invoiceId : null,
            ReadingId = type == ComplaintType.ReadingObjection ? readingId : null,
            Description = text,
            DueDate = DateOnly.FromDateTime(now.UtcDateTime).AddDays(responseDays),
            CreatedAt = now,
            CreatedByUserId = userId
        };
    }

    // Start the review (or hand it over to someone else).
    public void StartReview(Guid userId)
    {
        if (IsClosed) throw new InvalidOperationException($"A complaint that is {Status} cannot be reviewed.");

        Status = ComplaintStatus.InReview;
        AssignedToUserId = userId;
    }

    public void Close(bool accepted, string resolution, Guid userId, DateTimeOffset now)
    {
        if (IsClosed) throw new InvalidOperationException($"The complaint is already {Status}.");
        ArgumentException.ThrowIfNullOrWhiteSpace(resolution);

        var text = resolution.Trim();
        if (text.Length > ResolutionMaxLength) throw new ArgumentException($"Resolution can be at most {ResolutionMaxLength} characters.", nameof(resolution));

        Status = accepted ? ComplaintStatus.Resolved : ComplaintStatus.Rejected;
        Resolution = text;
        ResolvedAt = now;
        ResolvedByUserId = userId;
        AssignedToUserId ??= userId;
    }
}
