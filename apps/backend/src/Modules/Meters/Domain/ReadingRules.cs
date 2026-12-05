using System.Globalization;

namespace Kcetas.Meters.Domain;

// Okuma doğrulama kuralları ve eşikleri tek yerde.
// Aşırı tüketim katsayısı parametre tablosundan gelir (Settings: readings.high_consumption_factor).
public static class ReadingRules
{
    // Günlük tüketim, son dönemlerin günlük ortalamasının bu katını aşarsa "aşırı tüketim". Parametre yoksa bu.
    public const decimal DefaultHighConsumptionFactor = 3m;

    // Ortalama için bakılan son geçerli okuma aralığı sayısı.
    public const int TypicalWindow = 3;

    // Gereksinim 10.1: aşırı tüketim veya sıfır tüketim anomali kontrolüne düşer.
    // Sadece rutin okumada bakılır: ilk/son/kesme/değişim okumaları operasyonel, kısa aralıklı olabilir.
    public static (bool IsAnomaly, string? Reason) CheckAnomaly(
        ReadingType type,
        decimal? consumption,
        DateTimeOffset? previousReadAt,
        DateTimeOffset readAt,
        decimal? typicalDailyConsumption,
        decimal highConsumptionFactor = DefaultHighConsumptionFactor)
    {
        if (type != ReadingType.Periodic || consumption is null || previousReadAt is null)
        {
            return (false, null);
        }

        if (consumption == 0)
        {
            return (true, "Zero consumption since the previous reading.");
        }

        if (typicalDailyConsumption is > 0)
        {
            var days = (decimal)Math.Max((readAt - previousReadAt.Value).TotalDays, 1);
            var daily = consumption.Value / days;

            if (daily > typicalDailyConsumption.Value * highConsumptionFactor)
            {
                // InvariantCulture: sunucu Türkçe kültürde çalışsa da İngilizce mesajda "70.83" yazsın, "70,83" değil.
                return (true, string.Create(CultureInfo.InvariantCulture,
                    $"Daily consumption {daily:0.##} kWh is more than {highConsumptionFactor}x the usual {typicalDailyConsumption.Value:0.##} kWh."));
            }
        }

        return (false, null);
    }

    // Son geçerli okumalardan (yeniden eskiye) günlük ortalama tüketim; hesaplanamıyorsa null.
    public static decimal? TypicalDailyConsumption(IReadOnlyList<MeterReading> validReadingsNewestFirst)
    {
        var totals = 0m;
        var days = 0d;

        foreach (var r in validReadingsNewestFirst.Take(TypicalWindow))
        {
            if (r.Consumption is null || r.PreviousValue is null) continue;

            var older = validReadingsNewestFirst.FirstOrDefault(x => x.ReadAt < r.ReadAt);
            if (older is null) continue;

            totals += r.Consumption.Value;
            days += Math.Max((r.ReadAt - older.ReadAt).TotalDays, 1);
        }

        return days > 0 ? totals / (decimal)days : null;
    }
}
