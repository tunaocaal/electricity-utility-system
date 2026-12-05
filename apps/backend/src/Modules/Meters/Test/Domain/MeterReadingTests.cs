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

    private static MeterReading Read(
        Meter meter, decimal value, DateTimeOffset at, MeterReading? previous = null,
        ReadingType type = ReadingType.Periodic, decimal? typical = null) =>
        MeterReading.Record(meter, type, ReadingSource.Manual, value, previous,
            hasReadingSinceInstall: previous is not null, typical, null, at, Reader, Now);

    [Fact]
    public void The_first_reading_has_no_previous_value_and_is_approved()
    {
        var meter = InstalledMeter();

        var r = Read(meter, 120.5m, Installed.AddDays(1), type: ReadingType.Initial);

        Assert.Equal(Point, r.ConsumptionPointId);
        Assert.Equal(120.5m, r.Value);
        Assert.Null(r.PreviousValue);
        Assert.Null(r.Consumption);
        Assert.Equal(ReadingStatus.Approved, r.Status);
    }

    [Fact]
    public void Consumption_is_the_difference_times_the_multiplier()
    {
        var meter = InstalledMeter(multiplier: 40);
        var first = Read(meter, 1000, Installed.AddDays(1));

        var second = Read(meter, 1100, Installed.AddDays(31), first);

        Assert.Equal(1000m, second.PreviousValue);
        Assert.Equal(4000m, second.Consumption);
    }

    [Fact]
    public void A_meter_that_is_not_installed_cannot_be_read()
    {
        var meter = Meter.Create("M-2", null, null, 2024, MeterPhase.SinglePhase, 1, Guid.CreateVersion7(), Now);

        Assert.Throws<InvalidOperationException>(() => Read(meter, 1, Now));
    }

    [Fact]
    public void A_reading_cannot_be_lower_than_the_previous_one()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(1));

        Assert.Throws<ArgumentOutOfRangeException>(() => Read(meter, 499.999m, Installed.AddDays(2), first));
    }

    [Fact]
    public void A_reading_must_come_after_the_previous_one()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(2));

        Assert.Throws<ArgumentOutOfRangeException>(() => Read(meter, 600, Installed.AddDays(1), first));
    }

    [Fact]
    public void A_reading_cannot_be_before_installation_or_in_the_future()
    {
        var meter = InstalledMeter();

        Assert.Throws<ArgumentOutOfRangeException>(() => Read(meter, 1, Installed.AddMinutes(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Read(meter, 1, Now.AddMinutes(10)));
    }

    [Fact]
    public void An_initial_reading_is_only_allowed_first()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            Read(meter, 600, Installed.AddDays(2), first, type: ReadingType.Initial));
    }

    [Fact]
    public void Zero_consumption_on_a_periodic_reading_needs_review()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(1));

        var second = Read(meter, 500, Installed.AddDays(31), first);

        Assert.True(second.IsAnomaly);
        Assert.Equal(ReadingStatus.PendingReview, second.Status);
    }

    [Fact]
    public void Much_higher_than_usual_consumption_needs_review()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(1));

        // 1000 kWh in 30 days = 33 per day; usual 10 kWh/day -> more than 3 times.
        var second = Read(meter, 1500, Installed.AddDays(31), first, typical: 10);

        Assert.True(second.IsAnomaly);
        Assert.Contains("usual", second.AnomalyReason);
    }

    [Fact]
    public void Normal_consumption_is_approved_directly()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(1));

        var second = Read(meter, 800, Installed.AddDays(31), first, typical: 10);

        Assert.False(second.IsAnomaly);
        Assert.Equal(ReadingStatus.Approved, second.Status);
    }

    [Fact]
    public void An_unreadable_reading_has_a_reason_and_no_value()
    {
        var r = MeterReading.RecordUnreadable(InstalledMeter(), ReadingSource.Manual, UnreadableReason.PremisesLocked, null,
            Installed.AddDays(1), Reader, Now);

        Assert.Null(r.Value);
        Assert.Equal(UnreadableReason.PremisesLocked, r.UnreadableReason);
        Assert.False(r.IsValidBase);
    }

    [Fact]
    public void Other_unreadable_reason_needs_a_note()
    {
        Assert.Throws<ArgumentException>(() =>
            MeterReading.RecordUnreadable(InstalledMeter(), ReadingSource.Manual, UnreadableReason.Other, " ",
                Installed.AddDays(1), Reader, Now));
    }

    [Fact]
    public void A_pending_reading_can_be_approved_or_rejected_once()
    {
        var meter = InstalledMeter();
        var first = Read(meter, 500, Installed.AddDays(1));
        var pending = Read(meter, 500, Installed.AddDays(31), first);

        pending.Reject(Reader, "Wrong meter photo", Now);

        Assert.Equal(ReadingStatus.Rejected, pending.Status);
        Assert.False(pending.IsValidBase);
        Assert.Throws<InvalidOperationException>(() => pending.Approve(Reader, Now));
    }

    [Fact]
    public void An_approved_reading_cannot_be_rejected()
    {
        var meter = InstalledMeter();
        var r = Read(meter, 500, Installed.AddDays(1));

        Assert.Throws<InvalidOperationException>(() => r.Reject(Reader, "x", Now));
    }

    [Fact]
    public void Typical_daily_consumption_averages_recent_intervals()
    {
        var meter = InstalledMeter();
        var r1 = Read(meter, 0, Installed.AddDays(1));
        var r2 = Read(meter, 100, Installed.AddDays(11), r1);    // 10 days, 100 kWh
        var r3 = Read(meter, 300, Installed.AddDays(21), r2);    // 10 days, 200 kWh

        var typical = ReadingRules.TypicalDailyConsumption([r3, r2, r1]);

        Assert.Equal(15m, typical);   // 300 kWh / 20 days
    }

    [Fact]
    public void The_first_reading_after_a_reinstall_has_no_consumption()
    {
        // Say the meter first counted up to 500 at another point, was removed, went back to stock and was installed here.
        var meter = Meter.Create("M-9", null, null, 2024, MeterPhase.SinglePhase, 1, Guid.CreateVersion7(), Installed);
        meter.Install(Guid.CreateVersion7(), Installed);
        var elsewhere = Read(meter, 500, Installed.AddDays(1));
        meter.Remove();
        typeof(Meter).GetProperty(nameof(Meter.Status))!.SetValue(meter, MeterStatus.InStock);   // back to stock (no flow for it yet)
        meter.Install(Point, Installed.AddDays(10));

        var first = MeterReading.Record(meter, ReadingType.MeterChange, ReadingSource.Manual, 510, elsewhere,
            hasReadingSinceInstall: false, null, null, Installed.AddDays(10), Reader, Now);

        Assert.Null(first.PreviousValue);
        Assert.Null(first.Consumption);
    }
}
