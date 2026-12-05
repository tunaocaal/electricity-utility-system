using System.Collections.Concurrent;
using Kcetas.Billing.Domain;
using Microsoft.Extensions.Logging;

namespace Kcetas.Billing.Infrastructure.Integration;

// GİB / ERP taklidi (gereksinim ENT-05 senaryoları). Davranışı çalışırken değiştirilebilir
// (POST /integrations/mock/scenario, sadece Development).
public enum MockScenario
{
    Success,            // kabul
    SchemaError,        // kalıcı: belge şemaya uymuyor
    RecipientNotFound,  // kalıcı: alıcı GİB'de kayıtlı değil
    Timeout,            // geçici: tekrar denenir
    FailTwiceThenOk     // her anahtar için ilk 2 deneme zaman aşımı, 3. kabul (retry'ı görmek için)
}

// Singleton: senaryo ve "daha önce gördüğüm anahtarlar" uygulama boyunca bellekte.
public sealed class MockIntegrationClient(ILogger<MockIntegrationClient> logger) : IIntegrationClient
{
    private readonly ConcurrentDictionary<string, string> _accepted = new();
    private readonly ConcurrentDictionary<string, int> _attempts = new();

    public MockScenario Scenario { get; set; } = MockScenario.Success;

    public Task<IntegrationResult> SendAsync(IntegrationRequest request, CancellationToken ct)
    {
        var attempt = _attempts.AddOrUpdate(request.IdempotencyKey, 1, (_, n) => n + 1);

        logger.LogInformation("Mock {Target} {Kind} correlation={CorrelationId} key={Key} attempt={Attempt} scenario={Scenario}",
            request.Target, request.Kind, request.CorrelationId, request.IdempotencyKey, attempt, Scenario);

        // Mükerrer belge (ENT-05): aynı anahtar daha önce kabul edildiyse karşı taraf yine AYNI referansı döner.
        // Bu sayede "gönderildi ama cevabı alamadık, tekrar yolladık" durumu çift fatura üretmez.
        if (_accepted.TryGetValue(request.IdempotencyKey, out var existing))
        {
            return Task.FromResult(IntegrationResult.Ok(existing));
        }

        var result = Scenario switch
        {
            MockScenario.SchemaError => IntegrationResult.Fail("SCHEMA_ERROR", "Document does not match the UBL-TR schema.", transient: false),
            MockScenario.RecipientNotFound => IntegrationResult.Fail("RECIPIENT_NOT_FOUND", "Recipient is not registered for e-invoice.", transient: false),
            MockScenario.Timeout => IntegrationResult.Fail("TIMEOUT", "The service did not answer in time.", transient: true),
            MockScenario.FailTwiceThenOk when attempt <= 2 => IntegrationResult.Fail("TIMEOUT", "The service did not answer in time.", transient: true),
            _ => Accept(request)
        };

        return Task.FromResult(result);
    }

    private IntegrationResult Accept(IntegrationRequest request)
    {
        var prefix = request.Target switch
        {
            IntegrationTarget.GibEInvoice => "EF",
            IntegrationTarget.GibEArchive => "EA",
            _ => "ERP"
        };

        var reference = $"{prefix}-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        _accepted[request.IdempotencyKey] = reference;
        return IntegrationResult.Ok(reference);
    }
}
