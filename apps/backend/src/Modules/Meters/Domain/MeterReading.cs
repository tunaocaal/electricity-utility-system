namespace Kcetas.Meters.Domain;

// Sayaçtan okunan endeks: sayacın ilk takıldığından beri saydığı toplam enerji (kWh).
// Tüketim bir okumada değil, İKİ okuma arasındaki farkta: (yeni - önceki) * sayaç çarpanı.
// Şimdilik tek zamanlı (T); gündüz/puant/gece (T1/T2/T3) sonra.
public sealed class MeterReading
{
    public const decimal MaxValue = 99_999_999m;

    // Saha cihazının saati birkaç dakika ileride olabilir; bundan fazlası "gelecekte" sayılır.
    public static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public Guid Id { get; private set; }
    public Guid MeterId { get; private set; }

    // Okuma anında sayacın takılı olduğu tüketim noktası: sayaç sonra başka yere takılsa da
    // bu okumanın nereye ait olduğu (faturası kime kesileceği) belli kalsın.
    public Guid ConsumptionPointId { get; private set; }

    public decimal Value { get; private set; }

    // Sayacın başında okunduğu an (kayıt anı değil: saha personeli internetsiz yerde okuyup sonra gönderebilir).
    public DateTimeOffset ReadAt { get; private set; }

    public Guid ReadByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private MeterReading() { }

    // previous: bu sayacın en son okuması (yoksa null). Kurallar ona göre kontrol edilir.
    public static MeterReading Create(
        Meter meter,
        MeterReading? previous,
        decimal value,
        DateTimeOffset readAt,
        Guid readByUserId,
        DateTimeOffset now)
    {
        if (meter.Status != MeterStatus.Installed || meter.ConsumptionPointId is not { } pointId)
        {
            throw new InvalidOperationException("Only an installed meter can be read.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxValue);

        if (readAt > now + ClockTolerance)
        {
            throw new ArgumentOutOfRangeException(nameof(readAt), "A reading cannot be in the future.");
        }

        // Okuma, sayaç bu noktaya takılmadan önce yapılmış olamaz.
        if (readAt < meter.InstalledAt)
        {
            throw new ArgumentOutOfRangeException(nameof(readAt), "A reading cannot be before the meter was installed.");
        }

        if (previous is not null)
        {
            if (previous.MeterId != meter.Id)
            {
                throw new ArgumentException("Previous reading belongs to another meter.", nameof(previous));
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
        }

        if (readByUserId == Guid.Empty)
        {
            throw new ArgumentException("Reader is required.", nameof(readByUserId));
        }

        return new MeterReading
        {
            Id = Guid.CreateVersion7(),
            MeterId = meter.Id,
            ConsumptionPointId = pointId,
            Value = value,
            ReadAt = readAt,
            ReadByUserId = readByUserId,
            CreatedAt = now
        };
    }

    // Bu okumayla bir önceki arasındaki tüketim (kWh).
    public static decimal Consumption(decimal previousValue, decimal currentValue, decimal multiplier)
        => (currentValue - previousValue) * multiplier;
}
