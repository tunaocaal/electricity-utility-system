using Kcetas.Billing.Domain;

namespace Kcetas.Billing.Infrastructure.Integration;

// Dış sisteme (GİB, ERP) gönderim. Staj projesinde gerçek gönderim yok (gereksinim 6.2):
// MockIntegrationClient bunu taklit eder. Gerçek bir GİB entegratörü gelirse sadece bu arayüzün
// yeni bir uygulaması yazılır; outbox ve işçi değişmez.
public interface IIntegrationClient
{
    Task<IntegrationResult> SendAsync(IntegrationRequest request, CancellationToken ct);
}

public sealed record IntegrationRequest(
    IntegrationTarget Target, OutboxMessageKind Kind, string IdempotencyKey, Guid CorrelationId, string Payload);

// Transient: tekrar denemeye değer mi (zaman aşımı evet, şema hatası hayır).
public sealed record IntegrationResult(bool Success, string? Reference, string? ErrorCode, string? ErrorMessage, bool Transient)
{
    public static IntegrationResult Ok(string reference) => new(true, reference, null, null, false);
    public static IntegrationResult Fail(string code, string message, bool transient) => new(false, null, code, message, transient);
}
