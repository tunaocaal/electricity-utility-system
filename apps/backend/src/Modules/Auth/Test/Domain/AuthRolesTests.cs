using Kcetas.Auth.Contracts;
using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Tests.Domain;

// Contracts'taki rol adları token'a yazılan enum adlarıyla aynı olmalı; yoksa IsInRole hep false döner.
public class AuthRolesTests
{
    [Fact]
    public void Role_names_match_the_enum()
    {
        Assert.Equal(nameof(UserRole.Admin), AuthRoles.Admin);
        Assert.Equal(nameof(UserRole.Staff), AuthRoles.Staff);
    }
}
