using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Tests.Domain;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_normalizes_the_email()
    {
        var user = User.Create("  Ali.Veli@KCETAS.com ", "hash", UserRole.Staff, Now);

        Assert.Equal("ali.veli@kcetas.com", user.Email);
    }

    [Fact]
    public void Create_gives_each_user_a_new_id()
    {
        var a = User.Create("a@kcetas.com", "hash", UserRole.Staff, Now);
        var b = User.Create("b@kcetas.com", "hash", UserRole.Staff, Now);

        Assert.NotEqual(Guid.Empty, a.Id);
        Assert.NotEqual(a.Id, b.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_rejects_an_empty_email(string email)
    {
        Assert.Throws<ArgumentException>(() => User.Create(email, "hash", UserRole.Staff, Now));
    }

    [Fact]
    public void Create_keeps_the_role()
    {
        var user = User.Create("a@kcetas.com", "hash", UserRole.Admin, Now);

        Assert.Equal(UserRole.Admin, user.Role);
    }

    [Fact]
    public void Create_rejects_an_undefined_role()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => User.Create("a@kcetas.com", "hash", (UserRole)99, Now));
    }

    [Fact]
    public void Create_rejects_an_empty_password_hash()
    {
        Assert.Throws<ArgumentException>(() => User.Create("a@kcetas.com", "", UserRole.Staff, Now));
    }
}
