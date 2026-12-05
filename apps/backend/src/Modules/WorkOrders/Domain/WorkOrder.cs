namespace Kcetas.WorkOrders.Domain;

// Saha iş emri: bir tüketim noktasında yapılacak operasyon (bağlama, değişim, sökme).
// Sonucu (seri no, mühür, endeksler) tamamlanırken girilir ve Meters modülüne işlenir.
public sealed class WorkOrder
{
    public const int DescriptionMaxLength = 1000;
    public const int ReasonTextMaxLength = 500;
    public const int SealNumberMaxLength = 30;
    public const int ReportNumberMaxLength = 30;

    public Guid Id { get; private set; }

    // İnsanların kullandığı numara (700001...). Sequence'ten; kaydedilince dolar.
    public long Number { get; private set; }

    public WorkOrderType Type { get; private set; }
    public WorkOrderStatus Status { get; private set; }
    public WorkOrderPriority Priority { get; private set; }

    // Subscriptions modülündeki tüketim noktası (FK yok, IConsumptionPoints ile kontrol edildi).
    public Guid ConsumptionPointId { get; private set; }

    // Kesme / açmada etkilenen sözleşme (oluştururken noktanın açık sözleşmesi).
    public Guid? SubscriptionId { get; private set; }

    // Değişim / sökme nedeni (bağlamada yok).
    public WorkOrderReason? Reason { get; private set; }
    public string? Description { get; private set; }
    public DateOnly? PlannedDate { get; private set; }

    // SAH-07: korumalı abonede kesme, saha amiri onaylamadan atanamaz.
    public bool RequiresApproval { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }

    // Atanan saha personeli (Auth modülündeki kullanıcı).
    public Guid? AssignedToUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? AssignedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }   // tamamlandı / başarısız / iptal anı

    // Sonuç (Completed): saha ekibinin girdiği bilgiler.
    public Guid? NewMeterId { get; private set; }
    public string? SealNumber { get; private set; }
    public decimal? InitialReading { get; private set; }     // yeni/takılan sayacın ilk endeksi
    public decimal? FinalReading { get; private set; }       // sökülen sayacın son endeksi
    public string? ReportNumber { get; private set; }        // tutanak no
    public string? ResultNote { get; private set; }

    // Başarısız / iptal gerekçesi.
    public string? FailureReason { get; private set; }

    private WorkOrder() { }

    public static bool NeedsReason(WorkOrderType type) => type is WorkOrderType.MeterReplacement or WorkOrderType.MeterRemoval;

    public static bool IsPowerOperation(WorkOrderType type) => type is WorkOrderType.Disconnection or WorkOrderType.Reconnection;

    // Sözleşmeye bağlı iş emirleri (kesme, açma, son okuma).
    public static bool NeedsSubscription(WorkOrderType type) => IsPowerOperation(type) || type == WorkOrderType.FinalReading;

    public bool IsOpen => Status is WorkOrderStatus.Open or WorkOrderStatus.Assigned or WorkOrderStatus.InProgress;

    public static WorkOrder Create(
        WorkOrderType type,
        Guid consumptionPointId,
        WorkOrderPriority priority,
        WorkOrderReason? reason,
        string? description,
        DateOnly? plannedDate,
        Guid createdByUserId,
        DateTimeOffset now,
        Guid? subscriptionId = null,
        bool requiresApproval = false)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (NeedsSubscription(type) && subscriptionId is null)
            throw new ArgumentException($"A {type} work order needs the subscription.", nameof(subscriptionId));
        if (!Enum.IsDefined(priority)) throw new ArgumentOutOfRangeException(nameof(priority));
        if (consumptionPointId == Guid.Empty) throw new ArgumentException("Consumption point is required.", nameof(consumptionPointId));
        if (createdByUserId == Guid.Empty) throw new ArgumentException("Creator is required.", nameof(createdByUserId));

        // Değişim ve sökmede neden zorunlu; diğerlerinde (bağlama, kesme, açma) yok.
        if (!NeedsReason(type) && reason is not null)
            throw new ArgumentException($"A {type} has no reason.", nameof(reason));
        if (NeedsReason(type) && reason is null)
            throw new ArgumentException("A reason is required for replacement and removal.", nameof(reason));
        if (reason is not null && !Enum.IsDefined(reason.Value))
            throw new ArgumentOutOfRangeException(nameof(reason));

        description = Optional(description, DescriptionMaxLength, nameof(description));

        if (reason == WorkOrderReason.Other && description is null)
            throw new ArgumentException("A description is required when the reason is Other.", nameof(description));

        return new WorkOrder
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Status = WorkOrderStatus.Open,
            Priority = priority,
            ConsumptionPointId = consumptionPointId,
            SubscriptionId = subscriptionId,
            RequiresApproval = requiresApproval,
            Reason = reason,
            Description = description,
            PlannedDate = plannedDate,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // Ata / başkasına ata (sahaya çıkmadan önce).
    public void Assign(Guid userId, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("Assignee is required.", nameof(userId));
        Ensure("assign", WorkOrderStatus.Open, WorkOrderStatus.Assigned);

        if (RequiresApproval && ApprovedAt is null)
        {
            throw new InvalidOperationException("This work order needs a supervisor's approval before it can be assigned.");
        }

        AssignedToUserId = userId;
        AssignedAt = now;
        Status = WorkOrderStatus.Assigned;
    }

    // SAH-07 onayı (saha amiri). Onay gerekmiyorsa ya da zaten verildiyse hata.
    public void Approve(Guid userId, DateTimeOffset now)
    {
        if (!RequiresApproval) throw new InvalidOperationException("This work order does not need an approval.");
        if (ApprovedAt is not null) throw new InvalidOperationException("This work order is already approved.");
        Ensure("approve", WorkOrderStatus.Open);

        ApprovedAt = now;
        ApprovedByUserId = userId;
    }

    // Atanan personel sahaya çıktı.
    public void Start(Guid userId, DateTimeOffset now)
    {
        Ensure("start", WorkOrderStatus.Assigned);
        EnsureAssignee(userId);

        StartedAt = now;
        Status = WorkOrderStatus.InProgress;
    }

    // Sonucu doğrula (tamamlamadan önce, Meters'a gitmeden): eksik alan varsa hata listesi.
    // Gereksinim 5.2.3 / SAH-REQ-03: tipe göre zorunlu alanlar.
    // Sayaçla ya da enerjiyle fiziksel işlem: gereksinimde fotoğraf alanı olan iş emirleri.
    public static bool NeedsPhoto(WorkOrderType type) =>
        type is WorkOrderType.MeterInstallation or WorkOrderType.MeterReplacement or WorkOrderType.MeterRemoval or WorkOrderType.Disconnection;

    public IReadOnlyList<(string Field, string Error)> ValidateResult(WorkOrderResult r)
    {
        var errors = new List<(string, string)>();

        void Require(bool ok, string field, string error)
        {
            if (!ok) errors.Add((field, error));
        }

        var needsNewMeter = Type is WorkOrderType.MeterInstallation or WorkOrderType.MeterReplacement;
        var needsFinal = Type is WorkOrderType.MeterReplacement or WorkOrderType.MeterRemoval;
        var needsSeal = needsNewMeter || IsPowerOperation(Type);

        Require(!needsNewMeter || r.NewMeterId is not null && r.NewMeterId != Guid.Empty, nameof(r.NewMeterId), "New meter is required.");
        Require(!needsSeal || !string.IsNullOrWhiteSpace(r.SealNumber), nameof(r.SealNumber), "Seal number is required.");
        Require(!needsNewMeter || r.InitialReading is not null, nameof(r.InitialReading), "Initial reading of the new meter is required.");
        Require(!needsFinal || r.FinalReading is not null, nameof(r.FinalReading), "Final reading of the removed meter is required.");
        Require(!needsFinal || !string.IsNullOrWhiteSpace(r.ReportNumber), nameof(r.ReportNumber), "Report (tutanak) number is required.");

        // SAH-03: kesmede kesme endeksi zorunlu; son okuma iş emrinde de son endeks (ikisi de FinalReading alanına girilir).
        Require(Type is not (WorkOrderType.Disconnection or WorkOrderType.FinalReading) || r.FinalReading is not null, nameof(r.FinalReading), "The reading is required.");

        Require(needsNewMeter || r.NewMeterId is null, nameof(r.NewMeterId), "A removal has no new meter.");
        Require(r.InitialReading is null or >= 0, nameof(r.InitialReading), "Reading cannot be negative.");
        Require(r.FinalReading is null or >= 0, nameof(r.FinalReading), "Reading cannot be negative.");
        Require(r.SealNumber is null || r.SealNumber.Trim().Length <= SealNumberMaxLength, nameof(r.SealNumber), "Seal number is too long.");
        Require(r.ReportNumber is null || r.ReportNumber.Trim().Length <= ReportNumberMaxLength, nameof(r.ReportNumber), "Report number is too long.");

        return errors;
    }

    // Saha sonucu girildi ve Meters'a başarıyla işlendi.
    public void Complete(WorkOrderResult result, Guid userId, DateTimeOffset now)
    {
        Ensure("complete", WorkOrderStatus.InProgress);
        EnsureAssignee(userId);

        if (ValidateResult(result) is { Count: > 0 } errors)
        {
            throw new ArgumentException(string.Join(" ", errors.Select(e => e.Error)));
        }

        NewMeterId = result.NewMeterId;
        SealNumber = result.SealNumber?.Trim().ToUpperInvariant();
        InitialReading = result.InitialReading;
        FinalReading = result.FinalReading;
        ReportNumber = result.ReportNumber?.Trim();
        ResultNote = Optional(result.Note, DescriptionMaxLength, nameof(result.Note));
        FinishedAt = now;
        Status = WorkOrderStatus.Completed;
    }

    // Sahada yapılamadı (iç tesisat uygun değil, adreste kimse yok...).
    public void Fail(string reason, Guid userId, DateTimeOffset now)
    {
        Ensure("fail", WorkOrderStatus.InProgress);
        EnsureAssignee(userId);

        FailureReason = Required(reason, ReasonTextMaxLength, nameof(reason));
        FinishedAt = now;
        Status = WorkOrderStatus.Failed;
    }

    // Sahaya çıkılmadan vazgeçildi.
    public void Cancel(string reason, DateTimeOffset now)
    {
        Ensure("cancel", WorkOrderStatus.Open, WorkOrderStatus.Assigned);

        FailureReason = Required(reason, ReasonTextMaxLength, nameof(reason));
        FinishedAt = now;
        Status = WorkOrderStatus.Cancelled;
    }

    private void Ensure(string action, params WorkOrderStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new InvalidOperationException($"Cannot {action} a work order that is {Status}.");
        }
    }

    // Sahada işlem yapan, iş emrinin atandığı kişi olmalı.
    private void EnsureAssignee(Guid userId)
    {
        if (AssignedToUserId != userId)
        {
            throw new UnauthorizedAccessException("Only the assigned person can do this.");
        }
    }

    private static string Required(string value, int maxLength, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        value = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value.Length, maxLength, paramName);
        return value;
    }

    private static string? Optional(string? value, int maxLength, string paramName) =>
        string.IsNullOrWhiteSpace(value) ? null : Required(value, maxLength, paramName);
}

// Saha sonucu (tamamlarken girilen).
public sealed record WorkOrderResult(
    Guid? NewMeterId = null,
    string? SealNumber = null,
    decimal? InitialReading = null,
    decimal? FinalReading = null,
    string? ReportNumber = null,
    string? Note = null);
