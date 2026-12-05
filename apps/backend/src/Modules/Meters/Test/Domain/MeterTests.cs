using Kcetas.Meters.Domain;

namespace Kcetas.Meters.Tests.Domain;

public class MeterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static Meter Valid(
        string serial = "abc-123",
        string? brand = "Makel",
        int year = 2024,
        MeterPhase phase = MeterPhase.SinglePhase,
        decimal multiplier = 1) =>
        Meter.Create(serial, brand, "M1", year, phase, multiplier, UserId, Now);

    [Fact]
    public void A_new_meter_starts_in_stock_with_a_normalized_serial()
    {
        var meter = Valid(serial: "  abc-123 ");

        Assert.Equal("ABC-123", meter.SerialNumber);
        Assert.Equal(MeterStatus.InStock, meter.Status);
        Assert.Equal(UserId, meter.CreatedByUserId);
        Assert.Equal(Now, meter.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_brand_becomes_null(string brand)
    {
        Assert.Null(Valid(brand: brand).Brand);
    }

    [Theory]
    [InlineData(1949)]
    [InlineData(2027)]
    public void Manufacture_year_must_be_between_1950_and_this_year(int year)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(year: year));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void Multiplier_must_be_positive_and_not_huge(int multiplier)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(multiplier: multiplier));
    }

    [Fact]
    public void Undefined_phase_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(phase: (MeterPhase)42));
    }

    [Fact]
    public void Creator_is_required()
    {
        Assert.Throws<ArgumentException>(() =>
            Meter.Create("X1", null, null, 2024, MeterPhase.ThreePhase, 1, Guid.Empty, Now));
    }
}
