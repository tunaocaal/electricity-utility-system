using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class SubscriberTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void An_individual_has_only_personal_fields()
    {
        var s = Subscriber.CreateIndividual(" Ayşe ", "Yılmaz", "10000000146", "0352 111 22 33", "Ayse@Example.com", UserId, Now);

        Assert.Equal(SubscriberType.Individual, s.Type);
        Assert.Equal("Ayşe Yılmaz", s.DisplayName);
        Assert.Equal("10000000146", s.NationalId);
        Assert.Equal("ayse@example.com", s.Email);
        Assert.Null(s.CompanyName);
        Assert.Null(s.TaxNumber);
    }

    [Fact]
    public void A_corporate_subscriber_has_only_company_fields()
    {
        var s = Subscriber.CreateCorporate("Kayseri Un A.Ş.", "1234567890", null, null, UserId, Now);

        Assert.Equal(SubscriberType.Corporate, s.Type);
        Assert.Equal("Kayseri Un A.Ş.", s.DisplayName);
        Assert.Null(s.FirstName);
        Assert.Null(s.NationalId);
        Assert.Null(s.Phone);
    }

    [Fact]
    public void An_invalid_national_id_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateIndividual("A", "B", "12345678901", null, null, UserId, Now));
    }

    [Fact]
    public void An_invalid_tax_number_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateCorporate("X", "1234567891", null, null, UserId, Now));
    }

    [Fact]
    public void Names_are_required()
    {
        Assert.Throws<ArgumentException>(() =>
            Subscriber.CreateIndividual(" ", "B", "10000000146", null, null, UserId, Now));
    }
}
