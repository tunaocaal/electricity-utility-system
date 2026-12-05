using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;

namespace Kcetas.Subscriptions.Features;

// API'den dışarı çıkan sözleşme: ekranda Id'ler yetmez, abonenin adı ve adres de lazım.
//
// Neden constructor'lı (positional) record değil de { get; init; }?
// Bu tipe çevirdikten SONRA sorguya .Where(x => x.Id == ...) / .OrderBy(x => x.Number) ekliyoruz.
// EF Core "new X { Id = s.Id }" yazımında x.Id'nin s.Id olduğunu görüp SQL'e çevirebilir;
// "new X(s.Id, ...)" yazımında hangi parametrenin hangi property'ye gittiğini bilemez ve hata verir.
public sealed record SubscriptionResponse
{
    public required Guid Id { get; init; }
    public required long Number { get; init; }
    public required SubscriptionStatus Status { get; init; }
    public required DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public required decimal SecurityDeposit { get; init; }
    public DateTimeOffset? DepositPaidAt { get; init; }
    public DateTimeOffset? ActivatedAt { get; init; }
    public Guid? StartMeterId { get; init; }
    public decimal? StartReadingValue { get; init; }
    public required Guid SubscriberId { get; init; }
    public required string SubscriberName { get; init; }
    public required Guid ConsumptionPointId { get; init; }
    public required int DistrictId { get; init; }
    public required string Address { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? TerminatedAt { get; init; }
}

public static class SubscriptionQueries
{
    // Sözleşme + abone + tüketim noktası tek sorguda (SQL JOIN). Navigation property kullanmadığımız
    // için join'i açıkça yazıyoruz; liste ve tek kayıt endpoint'leri bunu paylaşır.
    public static IQueryable<SubscriptionResponse> SubscriptionResponses(this SubscriptionsDbContext db)
    {
        return
            from s in db.Subscriptions
            join sub in db.Subscribers on s.SubscriberId equals sub.Id
            join p in db.ConsumptionPoints on s.ConsumptionPointId equals p.Id
            select new SubscriptionResponse
            {
                Id = s.Id,
                Number = s.Number,
                Status = s.Status,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                SecurityDeposit = s.SecurityDeposit,
                DepositPaidAt = s.DepositPaidAt,
                ActivatedAt = s.ActivatedAt,
                StartMeterId = s.StartMeterId,
                StartReadingValue = s.StartReadingValue,
                SubscriberId = sub.Id,
                // Subscriber.DisplayName veritabanında yok (hesaplanan değer); SQL'e çevrilebilsin diye burada açık yazıyoruz.
                SubscriberName = sub.Type == SubscriberType.Individual ? sub.FirstName + " " + sub.LastName : sub.CompanyName!,
                ConsumptionPointId = p.Id,
                DistrictId = p.DistrictId,
                Address = p.Neighborhood + ", " + p.AddressLine,
                CreatedAt = s.CreatedAt,
                TerminatedAt = s.TerminatedAt
            };
    }
}
