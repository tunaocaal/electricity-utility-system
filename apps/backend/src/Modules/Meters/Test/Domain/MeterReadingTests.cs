using Kcetas.Meters.Domain;

namespace Kcetas.Meters.Tests.Domain;

public class MeterReadingTests
{
    private static readonly DateTimeOffset Installed = new(2026, 11, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Point = Guid.CreateVersion7();
    private static readonly Guid Reader = Guid.CreateVersion7();

    private static Meter InstalledMeter(decimal multiplier = 1)
    {
        var meter = Meter.Create("M-1", null, null, 2024, MeterPhase.SinglePhase, multiplier, Guid.CreateVersion7(), Installed);
        meter.Install(Point, Installed);
        return meter;
    }

    [Fact]
    public void The_first_reading_is_recorded_at_the_meters_point()
    {
        var meter = InstalledMeter();

        var r = MeterReading.Create(meter, null, 120.5m, Installed.AddDays(1), Reader, Now);

        Assert.Equal(meter.Id, r.MeterId);
        Assert.Equal(Point, r.ConsumptionPointId);
        Assert.Equal(120.5m, r.Value);
    }

    [Fact]
    public void A_meter_that_is_not_installed_cannot_be_read()
    {
        var meter = Meter.Create("M-2", null, null, 2024, MeterPhase.SinglePhase, 1, Guid.CreateVersion7(), Now);

        Assert.Throws<InvalidOperationException>(() => MeterReading.Create(meter, null, 1, Now, Reader, Now));
    }

    [Fact]
    public void A_reading_cannot_be_lower_than_the_previous_one()
    {
        var meter = InstalledMeter();
        var first = MeterReading.Create(meter, null, 500, Installed.AddDays(1), Reader, Now);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MeterReading.Create(meter, first, 499.999m, Installed.AddDays(2), Reader, Now));
    }

    [Fact]
    public void The_same_value_again_is_allowed_no_consumption()
    {
        var meter = InstalledMeter();
        var first = MeterReading.Create(meter, null, 500, Installed.AddDays(1), Reader, Now);

        var second = MeterReading.Create(meter, first, 500, Installed.AddDays(2), Reader, Now);

        Assert.Equal(0, MeterReading.Consumption(first.Value, second.Value, meter.Multiplier));
    }

    [Fact]
    public void A_reading_must_come_after_the_previous_one()
    {
        var meter = InstalledMeter();
        var first = MeterReading.Create(meter, null, 500, Installed.AddDays(2), Reader, Now);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MeterReading.Create(meter, first, 600, Installed.AddDays(1), Reader, Now));
    }

    [Fact]
    public void A_reading_cannot_be_before_installation_or_in_the_future()
    {
        var meter = InstalledMeter();

        Assert.Throws<ArgumentOutOfRangeException>(() => MeterReading.Create(meter, null, 1, Installed.AddMinutes(-1), Reader, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeterReading.Create(meter, null, 1, Now.AddMinutes(10), Reader, Now));
    }

    [Fact]
    public void A_few_minutes_of_clock_drift_is_tolerated()
    {
        var meter = InstalledMeter();

        var r = MeterReading.Create(meter, null, 1, Now.AddMinutes(3), Reader, Now);

        Assert.Equal(Now.AddMinutes(3), r.ReadAt);
    }

    [Fact]
    public void Consumption_is_the_difference_times_the_multiplier()
    {
        Assert.Equal(4000m, MeterReading.Consumption(1000m, 1100m, 40m));
    }
}
