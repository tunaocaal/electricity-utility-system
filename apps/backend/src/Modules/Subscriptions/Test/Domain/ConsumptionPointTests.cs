using Kcetas.Subscriptions.Contracts;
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
        ConsumptionPoint.Create(null, districtId, neighborhood, buildingNo, "3", addressLine, null, null, power,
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

    [Fact]
    public void A_new_point_waits_for_connection_and_cannot_start_a_subscription()
    {
        var point = Valid();

        Assert.Equal(ConsumptionPointStatus.PendingConnection, point.Status);
        Assert.False(point.CanStartSubscription);
    }

    [Fact]
    public void The_full_life_cycle()
    {
        var point = Valid();

        point.ApproveConnection(Now);
        Assert.True(point.CanStartSubscription);

        point.Activate();
        Assert.Equal(ConsumptionPointStatus.Active, point.Status);
        Assert.False(point.CanStartSubscription);

        point.Deactivate();
        Assert.Equal(ConsumptionPointStatus.Passive, point.Status);
        Assert.True(point.CanStartSubscription);

        point.Close();
        Assert.Equal(ConsumptionPointStatus.Closed, point.Status);
    }

    [Fact]
    public void An_active_point_cannot_be_closed_and_a_pending_one_cannot_be_activated()
    {
        var active = Valid();
        active.ApproveConnection(Now);
        active.Activate();
        Assert.Throws<InvalidOperationException>(() => active.Close());

        Assert.Throws<InvalidOperationException>(() => Valid().Activate());
    }

    [Fact]
    public void A_closed_point_stays_closed()
    {
        var point = Valid();
        point.Close();

        Assert.Throws<InvalidOperationException>(() => point.ApproveConnection(Now));
    }

    [Fact]
    public void A_given_unique_code_is_kept_in_upper_case()
    {
        var point = ConsumptionPoint.Create(" pys-123 ", 3807, "M", null, null, "A", null, null, 5, ConsumerGroup.Residential, UserId, Now);

        Assert.Equal("PYS-123", point.UniqueCode);
    }

    [Fact]
    public void Coordinates_come_together_and_in_range()
    {
        Assert.Throws<ArgumentException>(() =>
            ConsumptionPoint.Create(null, 3807, "M", null, null, "A", 38.7m, null, 5, ConsumerGroup.Residential, UserId, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConsumptionPoint.Create(null, 3807, "M", null, null, "A", 91m, 35m, 5, ConsumerGroup.Residential, UserId, Now));
    }
}
