using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class SubscriptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly Guid Meter = Guid.CreateVersion7();
    private static readonly Guid Reading = Guid.CreateVersion7();

    private static Subscription New(decimal deposit = 500) =>
        Subscription.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Start, deposit, Guid.CreateVersion7(), Now);

    private static Subscription Active()
    {
        var s = New();
        s.RecordDepositPayment(Now);
        s.Activate(Meter, Reading, 1200, Now);
        return s;
    }

    [Fact]
    public void With_a_deposit_it_waits_for_the_deposit()
    {
        var s = New(deposit: 500);

        Assert.Equal(SubscriptionStatus.AwaitingDeposit, s.Status);
        Assert.Null(s.DepositPaidAt);
    }

    [Fact]
    public void Without_a_deposit_it_waits_for_activation()
    {
        Assert.Equal(SubscriptionStatus.AwaitingActivation, New(deposit: 0).Status);
    }

    [Fact]
    public void It_cannot_be_activated_before_the_deposit_is_paid()
    {
        Assert.Throws<InvalidOperationException>(() => New().Activate(Meter, Reading, 1200, Now));
    }

    [Fact]
    public void Activation_keeps_the_start_reading()
    {
        var s = Active();

        Assert.Equal(SubscriptionStatus.Active, s.Status);
        Assert.Equal(Meter, s.StartMeterId);
        Assert.Equal(1200m, s.StartReadingValue);
        Assert.Equal(Now, s.ActivatedAt);
    }

    [Fact]
    public void Activation_needs_a_reading()
    {
        var s = New(deposit: 0);

        Assert.Throws<ArgumentException>(() => s.Activate(Guid.Empty, Guid.Empty, 0, Now));
    }

    [Fact]
    public void Deposit_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => New(deposit: -1));
    }

    [Fact]
    public void Terminating_an_active_subscription_reports_it_was_in_use()
    {
        var s = Active();

        var wasInUse = s.Terminate(new DateOnly(2027, 3, 31), Now);

        Assert.True(wasInUse);
        Assert.Equal(SubscriptionStatus.Terminated, s.Status);
        Assert.Equal(new DateOnly(2027, 3, 31), s.EndDate);
    }

    [Fact]
    public void A_pending_subscription_can_be_cancelled()
    {
        var s = New();

        Assert.False(s.Terminate(Start, Now));
        Assert.Equal(SubscriptionStatus.Terminated, s.Status);
    }

    [Fact]
    public void End_date_cannot_be_before_start()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Active().Terminate(Start.AddDays(-1), Now));
    }

    [Fact]
    public void A_terminated_subscription_cannot_be_terminated_again()
    {
        var s = Active();
        s.Terminate(Start, Now);

        Assert.Throws<InvalidOperationException>(() => s.Terminate(Start, Now));
    }

    [Fact]
    public void Suspend_and_resume_are_idempotent()
    {
        var s = Active();

        s.Suspend(Now);
        s.Suspend(Now);
        Assert.Equal(SubscriptionStatus.Suspended, s.Status);

        s.Resume();
        s.Resume();
        Assert.Equal(SubscriptionStatus.Active, s.Status);
        Assert.Null(s.SuspendedAt);
    }

    [Fact]
    public void A_pending_subscription_cannot_be_suspended()
    {
        Assert.Throws<InvalidOperationException>(() => New().Suspend(Now));
    }
}
