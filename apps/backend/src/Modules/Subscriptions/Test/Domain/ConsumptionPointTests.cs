using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class ConsumptionPointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static ConsumptionPoint Valid(
        int districtId = 3807,
        string neighborhood = "Sahabiye",
        string? buildingNo = "12",
        string addressLine = "Atatürk Blv. No:12 D:3",
        decimal power = 10) =>
        ConsumptionPoint.Create(districtId, neighborhood, buildingNo, "3", addressLine, power,
            ConsumerGroup.Residential, UserId, Now);

    [Fact]
    public void Create_trims_text_and_keeps_values()
    {
        var point = Valid(neighborhood: "  Sahabiye ", addressLine: " Atatürk Blv. ");

        Assert.Equal(3807, point.DistrictId);
        Assert.Equal("Sahabiye", point.Neighborhood);
        Assert.Equal("Atatürk Blv.", point.AddressLine);
        Assert.Equal(ConsumerGroup.Residential, point.ConsumerGroup);
        Assert.Equal(UserId, point.CreatedByUserId);
    }

    [Fact]
    public void Empty_building_no_becomes_null()
    {
        Assert.Null(Valid(buildingNo: "  ").BuildingNo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Neighborhood_is_required(string neighborhood)
    {
        Assert.Throws<ArgumentException>(() => Valid(neighborhood: neighborhood));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100_001)]
    public void Connection_power_must_be_positive_and_not_huge(int power)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(power: power));
    }

    [Fact]
    public void District_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(districtId: 0));
    }
}
