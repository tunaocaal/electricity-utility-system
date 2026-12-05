using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class SubscriptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Start = new(2026, 12, 1);

    private static Subscription New(decimal deposit = 500) =>
        Subscription.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Start, deposit, Guid.CreateVersion7(), Now);

    [Fact]
    public void A_new_subscription_is_active_without_an_end_date()
    {
        var s = New();

        Assert.Equal(SubscriptionStatus.Active, s.Status);
        Assert.Equal(Start, s.StartDate);
        Assert.Null(s.EndDate);
        Assert.Equal(500, s.SecurityDeposit);
    }

    [Fact]
    public void Deposit_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => New(deposit: -1));
    }

    [Fact]
    public void Terminating_sets_the_end_date()
    {
        var s = New();

        s.Terminate(new DateOnly(2027, 3, 31), Now);

        Assert.Equal(SubscriptionStatus.Terminated, s.Status);
        Assert.Equal(new DateOnly(2027, 3, 31), s.EndDate);
        Assert.Equal(Now, s.TerminatedAt);
    }

    [Fact]
    public void Ending_on_the_start_day_is_allowed()
    {
        var s = New();

        s.Terminate(Start, Now);

        Assert.Equal(Start, s.EndDate);
    }

    [Fact]
    public void End_date_cannot_be_before_start()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => New().Terminate(Start.AddDays(-1), Now));
    }

    [Fact]
    public void A_terminated_subscription_cannot_be_terminated_again()
    {
        var s = New();
        s.Terminate(Start, Now);

        Assert.Throws<InvalidOperationException>(() => s.Terminate(Start, Now));
    }
}
