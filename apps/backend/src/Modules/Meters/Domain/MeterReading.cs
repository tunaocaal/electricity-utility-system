namespace Kcetas.Meters.Domain;

// Sayaçtan okunan endeks: sayacın ilk takıldığından beri saydığı toplam enerji (kWh).
// Tüketim bir okumada değil, İKİ okuma arasındaki farkta: (yeni - önceki) * sayaç çarpanı.
// Önceki endeks ve tüketim okuma anında hesaplanıp saklanır (sonradan değişmez, fatura buna dayanır).
// Şimdilik tek zamanlı (T); gündüz/puant/gece (T1/T2/T3) sonra.
public sealed class MeterReading
{
    public const decimal MaxValue = 99_999_999m;
    public const int NoteMaxLength = 500;

    // Saha cihazının saati birkaç dakika ileride olabilir; bundan fazlası "gelecekte" sayılır.
    public static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public Guid Id { get; private set; }
    public Guid MeterId { get; private set; }

    // Okuma anında sayacın takılı olduğu tüketim noktası: sayaç sonra başka yere takılsa da
    // bu okumanın nereye ait olduğu (faturası kime kesileceği) belli kalsın.
    public Guid ConsumptionPointId { get; private set; }

    public ReadingType Type { get; private set; }
    public ReadingSource Source { get; private set; }
    public ReadingStatus Status { get; private set; }

    // Okunan endeks. Okunamadıysa null ve UnreadableReason dolu.
    public decimal? Value { get; private set; }
    public UnreadableReason? UnreadableReason { get; private set; }

    // Karşılaştırılan önceki geçerli okumanın endeksi ve aradaki tüketim (kWh, çarpan dahil).
    // İlk okumada / okunamayan okumada null.
    public decimal? PreviousValue { get; private set; }
    public decimal? Consumption { get; private set; }

    public bool IsAnomaly { get; private set; }
    public string? AnomalyReason { get; private set; }

    // Saha notu (okunamama açıklaması vb.).
    public string? Note { get; private set; }

    // Sayacın başında okunduğu an (kayıt anı değil: saha personeli internetsiz yerde okuyup sonra gönderebilir).
    public DateTimeOffset ReadAt { get; private set; }

    public Guid ReadByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // Okuma bir iş emrinin sonucuysa o iş emri (WorkOrders modülü; FK yok). Aynı iş emrinin
    // sonucu iki kez işlenmesin diye idempotency anahtarı olarak da kullanılır.
    public Guid? WorkOrderId { get; private set; }

    // Saha cihazının okumaya verdiği Id (çevrimdışı kuyruk, SAH-REQ-05): aynı okuma iki kez gönderilirse tek kayıt.
    public Guid? ClientId { get; private set; }

    public void SetClientId(Guid clientId)
    {
        if (ClientId is not null) throw new InvalidOperationException("Client id is already set.");
        ClientId = clientId;
    }

    // Faturaya aktarıldıysa hangi fatura (Billing modülü; FK yok).
    public Guid? BilledInvoiceId { get; private set; }

    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private MeterReading() { }

    // Faturaya / sonraki okumaya baz olabilir mi?
    public bool IsValidBase => Value is not null && Status is ReadingStatus.Approved or ReadingStatus.Billed;

    // Okunan endeks.
    //   previous: bu sayacın en son GEÇERLİ okuması (IsValidBase), yoksa null.
    //   hasReadingSinceInstall: sayaç bu noktaya takıldığından beri geçerli okuma var mı (ilk okuma kuralı).
    //   typicalDailyConsumption: son dönemlerin günlük ortalaması (anomali kontrolü), yoksa null.
    public static MeterReading Record(
        Meter meter,
        ReadingType type,
        ReadingSource source,
        decimal value,
        MeterReading? previous,
        bool hasReadingSinceInstall,
        decimal? typicalDailyConsumption,
        string? note,
        DateTimeOffset readAt,
        Guid readByUserId,
        DateTimeOffset now,
        Guid? workOrderId = null,
        decimal highConsumptionFactor = ReadingRules.DefaultHighConsumptionFactor)
    {
        var reading = New(meter, type, source, note, readAt, readByUserId, now);
        reading.WorkOrderId = workOrderId;

        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxValue);

        // İlk okuma sadece takıldıktan sonraki ilk geçerli okuma olabilir.
        if (type == ReadingType.Initial && hasReadingSinceInstall)
        {
            throw new InvalidOperationException("An initial reading is only allowed before any other reading at this installation.");
        }

        if (previous is not null)
        {
            if (previous.MeterId != meter.Id || !previous.IsValidBase)
            {
                throw new ArgumentException("Previous reading must be a valid reading of the same meter.", nameof(previous));
            }

            if (readAt <= previous.ReadAt)
            {
                throw new ArgumentOutOfRangeException(nameof(readAt), "A reading must be after the previous one.");
            }

            // Sayaç geri saymaz: daha küçük değer ya yanlış okuma ya da sayaç değişmiş demektir.
            if (value < previous.Value)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A reading cannot be lower than the previous one.");
            }

            // Tüketim sadece AYNI takılma içindeki iki okuma arasında: önceki okuma sayacın bu noktaya
            // takılmasından önceyse (sayaç önce başka yerdeydi) aradaki fark başka bir adresin tüketimidir.
            // Bu yüzden takılma sonrası ilk okumanın (ilk endeks / değişimde yeni sayaç) tüketimi yok.
            if (previous.ReadAt >= meter.InstalledAt)
            {
                reading.PreviousValue = previous.Value;
                reading.Consumption = (value - previous.Value!.Value) * meter.Multiplier;
            }
        }

        reading.Value = value;
        (reading.IsAnomaly, reading.AnomalyReason) = ReadingRules.CheckAnomaly(
            type, reading.Consumption, previous?.ReadAt, readAt, typicalDailyConsumption, highConsumptionFactor);

        // Gereksinim 10.1: anomali varsa doğrulama bekler; yoksa doğrudan onaylı.
        reading.Status = reading.IsAnomaly ? ReadingStatus.PendingReview : ReadingStatus.Approved;

        return reading;
    }

    // Sayaç okunamadı: nedeni kaydedilir, endeks yok. Tüketim hesabına girmez, onay gerektirmez.
    public static MeterReading RecordUnreadable(
        Meter meter,
        ReadingSource source,
        UnreadableReason reason,
        string? note,
        DateTimeOffset readAt,
        Guid readByUserId,
        DateTimeOffset now)
    {
        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        if (reason == Domain.UnreadableReason.Other && string.IsNullOrWhiteSpace(note))
        {
            throw new ArgumentException("A note is required when the reason is Other.", nameof(note));
        }

        var reading = New(meter, ReadingType.Periodic, source, note, readAt, readByUserId, now);
        reading.UnreadableReason = reason;
        reading.Status = ReadingStatus.Approved;
        return reading;
    }

    // Anomalili okumayı bir yetkili onaylar ("evet, gerçekten bu kadar tüketmiş").
    public void Approve(Guid reviewerUserId, DateTimeOffset now)
    {
        EnsurePending();
        Status = ReadingStatus.Approved;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
    }

    // Hatalı okuma: hiçbir hesaba girmez, sayaç yeniden okunur.
    public void Reject(Guid reviewerUserId, string reason, DateTimeOffset now)
    {
        EnsurePending();
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = ReadingStatus.Rejected;
        RejectionReason = reason.Trim();
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
    }

    // Faturaya aktarıldı. Aynı fatura için tekrar çağrılırsa bir şey yapmaz (idempotent).
    public void MarkBilled(Guid invoiceId)
    {
        if (Status == ReadingStatus.Billed && BilledInvoiceId == invoiceId) return;

        if (Status != ReadingStatus.Approved)
        {
            throw new InvalidOperationException($"Only an approved reading can be billed (status: {Status}).");
        }

        Status = ReadingStatus.Billed;
        BilledInvoiceId = invoiceId;
    }

    // Fatura iptal edildi: okuma yeniden faturalanabilir.
    public void UnmarkBilled(Guid invoiceId)
    {
        if (Status != ReadingStatus.Billed || BilledInvoiceId != invoiceId) return;

        Status = ReadingStatus.Approved;
        BilledInvoiceId = null;
    }

    private void EnsurePending()
    {
        if (Status != ReadingStatus.PendingReview)
        {
            throw new InvalidOperationException($"Only a reading pending review can be approved or rejected (status: {Status}).");
        }
    }

    // İki türün ortak kısmı.
    private static MeterReading New(
        Meter meter, ReadingType type, ReadingSource source, string? note,
        DateTimeOffset readAt, Guid readByUserId, DateTimeOffset now)
    {
        if (meter.Status != MeterStatus.Installed || meter.ConsumptionPointId is not { } pointId)
        {
            throw new InvalidOperationException("Only an installed meter can be read.");
        }

        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (!Enum.IsDefined(source)) throw new ArgumentOutOfRangeException(nameof(source));

        if (readAt > now + ClockTolerance)
        {
            throw new ArgumentOutOfRangeException(nameof(readAt), "A reading cannot be in the future.");
        }

        // Okuma, sayaç bu noktaya takılmadan önce yapılmış olamaz.
        if (readAt < meter.InstalledAt)
        {
            throw new ArgumentOutOfRangeException(nameof(readAt), "A reading cannot be before the meter was installed.");
        }

        if (readByUserId == Guid.Empty)
        {
            throw new ArgumentException("Reader is required.", nameof(readByUserId));
        }

        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > NoteMaxLength }) throw new ArgumentOutOfRangeException(nameof(note));

        return new MeterReading
        {
            Id = Guid.CreateVersion7(),
            MeterId = meter.Id,
            ConsumptionPointId = pointId,
            Type = type,
            Source = source,
            Note = note,
            ReadAt = readAt,
            ReadByUserId = readByUserId,
            CreatedAt = now
        };
    }
}
