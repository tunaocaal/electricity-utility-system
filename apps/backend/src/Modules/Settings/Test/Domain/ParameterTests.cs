using Kcetas.Settings.Domain;

namespace Kcetas.Settings.Tests.Domain;

public class ParameterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Defaults_match_the_old_constants()
    {
        Assert.Equal(15, ParameterKeys.Find(ParameterKeys.DueDays)!.Default);
        Assert.Equal(5, ParameterKeys.Find(ParameterKeys.DisconnectionWaitBusinessDays)!.Default);
        Assert.Equal(250, ParameterKeys.Find(ParameterKeys.ReconnectionFee)!.Default);
        Assert.Equal(3, ParameterKeys.Find(ParameterKeys.HighConsumptionFactor)!.Default);
        Assert.Equal(5, ParameterKeys.Find(ParameterKeys.OutboxMaxAttempts)!.Default);
    }

    [Fact]
    public void Value_must_be_in_range()
    {
        var definition = ParameterKeys.Find(ParameterKeys.DueDays)!;
        var p = Parameter.Create(definition);

        Assert.Throws<ArgumentOutOfRangeException>(() => p.Update(definition, 0, Guid.NewGuid(), Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => p.Update(definition, 91, Guid.NewGuid(), Now));
    }

    [Fact]
    public void Integer_parameters_reject_fractions()
    {
        var definition = ParameterKeys.Find(ParameterKeys.DueDays)!;
        var p = Parameter.Create(definition);

        Assert.Throws<ArgumentException>(() => p.Update(definition, 10.5m, Guid.NewGuid(), Now));
    }

    [Fact]
    public void Update_records_who_and_when()
    {
        var definition = ParameterKeys.Find(ParameterKeys.ReconnectionFee)!;
        var p = Parameter.Create(definition);
        var user = Guid.NewGuid();

        p.Update(definition, 300.50m, user, Now);

        Assert.Equal(300.50m, p.Value);
        Assert.Equal(user, p.UpdatedByUserId);
        Assert.Equal(Now, p.UpdatedAt);
    }
}
