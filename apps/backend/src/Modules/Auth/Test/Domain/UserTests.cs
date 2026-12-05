using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Tests.Domain;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_normalizes_the_email()
    {
        var user = User.Create("  Ali.Veli@KCETAS.com ", "hash", Now);

        Assert.Equal("ali.veli@kcetas.com", user.Email);
    }

    [Fact]
    public void Create_gives_each_user_a_new_id()
    {
        var a = User.Create("a@kcetas.com", "hash", Now);
        var b = User.Create("b@kcetas.com", "hash", Now);

        Assert.NotEqual(Guid.Empty, a.Id);
        Assert.NotEqual(a.Id, b.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_rejects_an_empty_email(string email)
    {
        Assert.Throws<ArgumentException>(() => User.Create(email, "hash", Now));
    }

    [Fact]
    public void Create_rejects_an_empty_password_hash()
    {
        Assert.Throws<ArgumentException>(() => User.Create("a@kcetas.com", "", Now));
    }
}
