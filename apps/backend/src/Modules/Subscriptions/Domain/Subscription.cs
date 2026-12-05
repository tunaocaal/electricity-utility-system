namespace Kcetas.Subscriptions.Domain;

public enum SubscriptionStatus
{
    Active,      // elektrik bu abone adına kullanılıyor
    Terminated   // sözleşme bitti (taşınma, kapatma...)
}

// Abonelik sözleşmesi: bir abonenin bir tüketim noktasındaki elektriği kendi adına kullanması.
// Abone ve tüketim noktası aynı modülde olduğu için aralarında GERÇEK yabancı anahtar var
// (modüller arası Id taşımadan farklı olarak).
// Kural: bir tüketim noktasında aynı anda en fazla bir Active sözleşme olur.
public sealed class Subscription
{
    public const decimal MaxSecurityDeposit = 10_000_000m;

    public Guid Id { get; private set; }

    // İnsanların kullandığı numara (100001, 100002...). Veritabanı bir sequence'ten verir,
    // bu yüzden Create'te atanmaz; kaydedilince dolar.
    public long Number { get; private set; }

    public Guid SubscriberId { get; private set; }
    public Guid ConsumptionPointId { get; private set; }

    public SubscriptionStatus Status { get; private set; }

    // Gün yeterli, saat gerekmiyor: DateOnly.
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    // Güvence bedeli: abone ödemezse diye peşin alınan teminat (TL).
    public decimal SecurityDeposit { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? TerminatedAt { get; private set; }

    private Subscription() { }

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
            Status = SubscriptionStatus.Active,
            StartDate = startDate,
            SecurityDeposit = securityDeposit,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    public void Terminate(DateOnly endDate, DateTimeOffset now)
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException("Only an active subscription can be terminated.");
        }

        if (endDate < StartDate)
        {
            throw new ArgumentOutOfRangeException(nameof(endDate), "End date cannot be before the start date.");
        }

        Status = SubscriptionStatus.Terminated;
        EndDate = endDate;
        TerminatedAt = now;
    }
}
