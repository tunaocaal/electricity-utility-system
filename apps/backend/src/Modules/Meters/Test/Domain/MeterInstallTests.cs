using Kcetas.Meters.Domain;

namespace Kcetas.Meters.Tests.Domain;

public class MeterInstallTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Point = Guid.CreateVersion7();

    private static Meter InStock() =>
        Meter.Create("M-1", null, null, 2024, MeterPhase.SinglePhase, 1, Guid.CreateVersion7(), Now);

    [Fact]
    public void Installing_a_meter_in_stock_links_it_to_the_point()
    {
        var meter = InStock();

        meter.Install(Point, Now);

        Assert.Equal(MeterStatus.Installed, meter.Status);
        Assert.Equal(Point, meter.ConsumptionPointId);
        Assert.Equal(Now, meter.InstalledAt);
    }

    [Fact]
    public void An_installed_meter_cannot_be_installed_again()
    {
        var meter = InStock();
        meter.Install(Point, Now);

        Assert.Throws<InvalidOperationException>(() => meter.Install(Guid.CreateVersion7(), Now));
    }

    [Fact]
    public void Removing_unlinks_the_point_and_marks_it_removed()
    {
        var meter = InStock();
        meter.Install(Point, Now);

        meter.Remove();

        Assert.Equal(MeterStatus.Removed, meter.Status);
        Assert.Null(meter.ConsumptionPointId);
        Assert.Null(meter.InstalledAt);
    }

    [Fact]
    public void A_removed_meter_cannot_be_installed_without_returning_to_stock()
    {
        var meter = InStock();
        meter.Install(Point, Now);
        meter.Remove();

        Assert.Throws<InvalidOperationException>(() => meter.Install(Point, Now));
    }

    [Fact]
    public void A_meter_in_stock_cannot_be_removed()
    {
        Assert.Throws<InvalidOperationException>(() => InStock().Remove());
    }
}
