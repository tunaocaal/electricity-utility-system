using Kcetas.Auth.Contracts;
using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Tests.Domain;

// Role names in Contracts must match the enum names written to the token; otherwise IsInRole always returns false.
public class AuthRolesTests
{
    [Fact]
    public void Every_enum_role_has_a_matching_name_in_contracts()
    {
        var names = typeof(AuthRoles).GetFields()
            .Where(f => f.IsLiteral)
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToHashSet();

        Assert.Equal(Enum.GetNames<UserRole>().ToHashSet(), names);
    }

    [Fact]
    public void Meter_readers_and_auditors_cannot_see_personal_data()
    {
        Assert.DoesNotContain(AuthRoles.MeterReader, AuthRoles.PersonalDataViewers);
        Assert.DoesNotContain(AuthRoles.Auditor, AuthRoles.PersonalDataViewers);
        Assert.Contains(AuthRoles.CustomerRepresentative, AuthRoles.PersonalDataViewers);
    }
}
