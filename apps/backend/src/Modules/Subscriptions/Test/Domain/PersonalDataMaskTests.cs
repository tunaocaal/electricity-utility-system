using Kcetas.Subscriptions.Features;

namespace Kcetas.Subscriptions.Tests.Domain;

public class PersonalDataMaskTests
{
    [Fact]
    public void National_id_keeps_two_digits_on_each_end() => Assert.Equal("10*******46", PersonalDataMask.Id("10000000146"));

    [Fact]
    public void Phone_shows_only_the_last_two_digits() => Assert.Equal("*********33", PersonalDataMask.Phone("0352 111 22 33"));

    [Fact]
    public void Email_keeps_the_first_letter_and_the_domain() => Assert.Equal("a***@example.com", PersonalDataMask.Email("ayse@example.com"));

    [Fact]
    public void Nulls_stay_null()
    {
        Assert.Null(PersonalDataMask.Id(null));
        Assert.Null(PersonalDataMask.Phone(null));
        Assert.Null(PersonalDataMask.Email(null));
    }
}
