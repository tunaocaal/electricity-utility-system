using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Tests.Domain;

public class UserLockoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static User NewUser() => User.Create("a@kcetas.com", "hash", UserRole.Staff, Now);

    [Fact]
    public void Four_failures_do_not_lock()
    {
        var user = NewUser();

        for (var i = 0; i < User.MaxFailedLogins - 1; i++)
        {
            user.RecordFailedLogin(Now);
        }

        Assert.False(user.IsLockedOut(Now));
    }

    [Fact]
    public void The_fifth_failure_locks_for_fifteen_minutes()
    {
        var user = NewUser();

        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            user.RecordFailedLogin(Now);
        }

        Assert.True(user.IsLockedOut(Now));
        Assert.True(user.IsLockedOut(Now.AddMinutes(14)));
        Assert.False(user.IsLockedOut(Now.AddMinutes(15)));
    }

    [Fact]
    public void A_successful_login_resets_the_count()
    {
        var user = NewUser();

        for (var i = 0; i < User.MaxFailedLogins - 1; i++)
        {
            user.RecordFailedLogin(Now);
        }

        user.RecordSuccessfulLogin();
        user.RecordFailedLogin(Now);

        Assert.Equal(1, user.FailedLoginCount);
        Assert.False(user.IsLockedOut(Now));
    }
}
