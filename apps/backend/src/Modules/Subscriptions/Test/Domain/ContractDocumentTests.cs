using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class ContractDocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static ContractDocument.Data Data(bool synthetic)
    {
        var subscriber = Subscriber.CreateIndividual("Ayşe", "Yılmaz", "10000000146", new Contact("0352 111 22 33", null, SmsConsent: true), UserId, Now);
        if (synthetic) subscriber.MarkSynthetic();

        var point = ConsumptionPoint.Create(null, 3807, "Sahabiye", "12", "3", "Atatürk Blv.", null, null, 7.5m, ConsumerGroup.Residential, UserId, Now);
        var subscription = Subscription.Create(subscriber.Id, point.Id, new DateOnly(2026, 12, 1), 1250.5m, UserId, Now);

        return new ContractDocument.Data(subscription, subscriber, point, "Kocasinan", Now);
    }

    [Fact]
    public void Contains_the_parties_point_and_money_in_turkish_format()
    {
        var text = ContractDocument.Render(Data(synthetic: false));

        Assert.Contains("Ayşe Yılmaz", text);
        Assert.Contains("10000000146", text);
        Assert.Contains("Sahabiye, Atatürk Blv., No: 12, Daire: 3, Kocasinan", text);
        Assert.Contains("1.250,50 TL", text);
        Assert.Contains("Mesken", text);
        Assert.Contains("7,5 kW", text);
        Assert.Contains("05.12.2026 15:00 (TSİ)", text);
        Assert.Contains("MOCK", text);
        Assert.DoesNotContain("SENTETİK", text);
    }

    [Fact]
    public void Synthetic_subscribers_get_a_demo_banner()
    {
        Assert.StartsWith("*** DEMO - SENTETİK VERİ", ContractDocument.Render(Data(synthetic: true)));
    }
}
