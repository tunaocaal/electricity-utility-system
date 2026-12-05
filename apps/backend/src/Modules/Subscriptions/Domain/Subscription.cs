namespace Kcetas.Subscriptions.Domain;

// Sözleşme durum makinesi (gereksinim 3.1, ABN-01..07):
//
//   Create ─┬─ güvence > 0 ─> AwaitingDeposit ──(güvence ödendi)──┐
//           └─ güvence = 0 ─────────────────────────────────────> AwaitingActivation
//   AwaitingActivation ──(takılı sayaç + başlangıç endeksi)──> Active
//   Active <──> Suspended   (borçtan kesme / açma; açma-kesme adımında)
//   her durum ──(fesih)──> Terminated
//
// "Belge bekliyor" ve "taslak" durumları belge yönetimi gelince eklenecek.
public enum SubscriptionStatus
{
    AwaitingDeposit,     // güvence bedeli bekleniyor (ABN-03)
    AwaitingActivation,  // güvence tamam; takılı sayaç ve başlangıç endeksi bekleniyor (ABN-02)
    Active,              // elektrik bu abone adına kullanılıyor; fatura kesilir
    Suspended,           // askıda (örn. borçtan kesildi)
    Terminated           // feshedildi
}

// Abonelik sözleşmesi: bir abonenin bir tüketim noktasındaki elektriği kendi adına kullanması.
// Abone ve tüketim noktası aynı modülde olduğu için aralarında GERÇEK yabancı anahtar var.
// Kural (ABN-01): bir tüketim noktasında aynı anda en fazla bir AÇIK (Terminated olmayan) sözleşme.
public sealed class Subscription
{
    public const decimal MaxSecurityDeposit = 10_000_000m;

    public Guid Id { get; private set; }

    // İnsanların kullandığı numara (100001...). Veritabanı sequence'ten verir; kaydedilince dolar.
    public long Number { get; private set; }

    public Guid SubscriberId { get; private set; }
    public Guid ConsumptionPointId { get; private set; }

    public SubscriptionStatus Status { get; private set; }

    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    // Güvence bedeli: abone ödemezse diye peşin alınan teminat (TL). Ödendiği an DepositPaidAt.
    public decimal SecurityDeposit { get; private set; }
    public DateTimeOffset? DepositPaidAt { get; private set; }

    // Aktifleşme anındaki başlangıç endeksi: ilk faturanın tüketimi buradan hesaplanır.
    // Sayaç ve okuma Meters modülünde; burada sadece Id ve değer (modüller arası FK yok).
    public DateTimeOffset? ActivatedAt { get; private set; }
    public Guid? StartMeterId { get; private set; }
    public Guid? StartReadingId { get; private set; }
    public decimal? StartReadingValue { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? TerminatedAt { get; private set; }
    public DateTimeOffset? SuspendedAt { get; private set; }

    private Subscription() { }

    public bool IsOpen => Status != SubscriptionStatus.Terminated;

    public static Subscription Create(
        Guid subscriberId,
        Guid consumptionPointId,
        DateOnly startDate,
        decimal securityDeposit,
        Guid createdByUserId,
        DateTimeOffset now)
    {
        if (subscriberId == Guid.Empty)
        {
            throw new ArgumentException("Subscriber is required.", nameof(subscriberId));
        }

        if (consumptionPointId == Guid.Empty)
        {
            throw new ArgumentException("Consumption point is required.", nameof(consumptionPointId));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(securityDeposit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(securityDeposit, MaxSecurityDeposit);

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        return new Subscription
        {
            Id = Guid.CreateVersion7(),
            SubscriberId = subscriberId,
            ConsumptionPointId = consumptionPointId,
            // Güvence istenmiyorsa beklenecek bir şey yok.
            Status = securityDeposit > 0 ? SubscriptionStatus.AwaitingDeposit : SubscriptionStatus.AwaitingActivation,
            StartDate = startDate,
            SecurityDeposit = securityDeposit,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // Güvence bedeli tahsil edildi (ABN-03).
    public void RecordDepositPayment(DateTimeOffset now)
    {
        Ensure(SubscriptionStatus.AwaitingDeposit, "record a deposit payment");
        DepositPaidAt = now;
        Status = SubscriptionStatus.AwaitingActivation;
    }

    // Aktifleştir. startReading: noktada takılı sayacın en son geçerli okuması. Çağıranın bunu
    // Meters'tan alması, ABN-02'yi (takılı sayaç olmadan aktif sözleşme olmaz) da sağlamış olur.
    public void Activate(Guid meterId, Guid readingId, decimal readingValue, DateTimeOffset now)
    {
        Ensure(SubscriptionStatus.AwaitingActivation, "activate");

        if (meterId == Guid.Empty || readingId == Guid.Empty)
        {
            throw new ArgumentException("A start reading of the installed meter is required.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(readingValue);

        Status = SubscriptionStatus.Active;
        ActivatedAt = now;
        StartMeterId = meterId;
        StartReadingId = readingId;
        StartReadingValue = readingValue;
    }

    // Borçtan kesme sonrası askıya al. Zaten askıdaysa bir şey yapmaz (idempotent).
    public void Suspend(DateTimeOffset now)
    {
        if (Status == SubscriptionStatus.Suspended) return;
        Ensure(SubscriptionStatus.Active, "suspend");
        Status = SubscriptionStatus.Suspended;
        SuspendedAt = now;
    }

    // Açma sonrası tekrar aktif. Zaten aktifse bir şey yapmaz (idempotent).
    public void Resume()
    {
        if (Status == SubscriptionStatus.Active) return;
        Ensure(SubscriptionStatus.Suspended, "resume");
        Status = SubscriptionStatus.Active;
        SuspendedAt = null;
    }

    // Fesih. Henüz aktifleşmemiş sözleşme de feshedilebilir (vazgeçildi).
    // Dönüş: sözleşme fesihten önce Active/Suspended mıydı (tüketim noktası pasife düşmeli mi).
    public bool Terminate(DateOnly endDate, DateTimeOffset now)
    {
        if (Status == SubscriptionStatus.Terminated)
        {
            throw new InvalidOperationException("The subscription is already terminated.");
        }

        if (endDate < StartDate)
        {
            throw new ArgumentOutOfRangeException(nameof(endDate), "End date cannot be before the start date.");
        }

        var wasInUse = Status is SubscriptionStatus.Active or SubscriptionStatus.Suspended;

        Status = SubscriptionStatus.Terminated;
        EndDate = endDate;
        TerminatedAt = now;

        return wasInUse;
    }

    private void Ensure(SubscriptionStatus expected, string action)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException($"Cannot {action} while the subscription is {Status}.");
        }
    }
}
