using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class SubscriberTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Contact Phone = new("0352 111 22 33");

    [Fact]
    public void An_individual_has_only_personal_fields()
    {
        var s = Subscriber.CreateIndividual(" Ayşe ", "Yılmaz", "10000000146", new Contact("0352 111 22 33", "Ayse@Example.com", SmsConsent: true), UserId, Now);

        Assert.Equal(SubscriberType.Individual, s.Type);
        Assert.Equal("Ayşe Yılmaz", s.DisplayName);
        Assert.Equal("10000000146", s.NationalId);
        Assert.Equal("ayse@example.com", s.Email);
        Assert.Null(s.CompanyName);
        Assert.Null(s.TaxNumber);
        Assert.True(s.SmsConsent);
    }

    [Fact]
    public void A_corporate_subscriber_has_only_company_fields()
    {
        var s = Subscriber.CreateCorporate("Kayseri Un A.Ş.", "1234567890", new Contact("0352 222 33 44"), UserId, Now);

        Assert.Equal(SubscriberType.Corporate, s.Type);
        Assert.Equal("Kayseri Un A.Ş.", s.DisplayName);
        Assert.Null(s.FirstName);
        Assert.Null(s.NationalId);
        Assert.Equal("0352 222 33 44", s.Phone);
        Assert.False(s.SmsConsent);
    }

    [Fact]
    public void An_invalid_national_id_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateIndividual("A", "B", "12345678901", Phone, UserId, Now));
    }

    [Fact]
    public void An_invalid_tax_number_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateCorporate("X", "1234567891", Phone, UserId, Now));
    }

    [Fact]
    public void Names_are_required()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateIndividual(" ", "B", "10000000146", Phone, UserId, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("0352-ABC-2233")]
    public void A_valid_phone_is_required(string phone)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            Subscriber.CreateIndividual("A", "B", "10000000146", new Contact(phone), UserId, Now));
    }

    [Fact]
    public void Email_consent_needs_an_email()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateIndividual("A", "B", "10000000146", new Contact("0352 111 22 33", EmailConsent: true), UserId, Now));
    }

    [Fact]
    public void Protection_needs_a_reason()
    {
        var s = Subscriber.CreateIndividual("A", "B", "10000000146", Phone, UserId, Now);

        Assert.Throws<ArgumentException>(() => s.SetProtection(DisconnectionProtection.Blocked, " ", Now));

        s.SetProtection(DisconnectionProtection.ManualApproval, "Evde oksijen konsantratörü", Now);
        Assert.Equal(DisconnectionProtection.ManualApproval, s.Protection);
        Assert.Equal(Now, s.ProtectionChangedAt);
    }
}
