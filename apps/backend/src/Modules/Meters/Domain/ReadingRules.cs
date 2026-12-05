using System.Globalization;

namespace Kcetas.Meters.Domain;

// Reading validation rules and thresholds in one place. The high consumption factor comes from the
// parameter table (Settings: readings.high_consumption_factor).
public static class ReadingRules
{
    // Daily consumption above this multiple of the recent daily average is "high consumption". Used when there is no parameter.
    public const decimal DefaultHighConsumptionFactor = 3m;

    // Number of recent valid reading intervals used for the average.
    public const int TypicalWindow = 3;

    // Requirement 10.1: high or zero consumption goes to the anomaly check. Only for routine readings:
    // initial/final/disconnection/replacement readings are operational and may be close together.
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
                // InvariantCulture: even if the server runs in a Turkish culture, the English message says "70.83", not "70,83".
                return (true, string.Create(CultureInfo.InvariantCulture,
                    $"Daily consumption {daily:0.##} kWh is more than {highConsumptionFactor}x the usual {typicalDailyConsumption.Value:0.##} kWh."));
            }
        }

        return (false, null);
    }

    // Average daily consumption from recent valid readings (newest first); null if it cannot be calculated.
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
