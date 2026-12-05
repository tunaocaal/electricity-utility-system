using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;

namespace Kcetas.Subscriptions.Features;

// The contract as it leaves the API: Ids are not enough on screen, the subscriber name and the address are needed too.
// || Why { get; init; } and not a positional record with a constructor?
// We add .Where(x => x.Id == ...) / .OrderBy(x => x.Number) to the query AFTER projecting to this type.
// EF Core can see that x.Id is s.Id in "new X { Id = s.Id }" and translate it to SQL;
// with "new X(s.Id, ...)" it cannot tell which parameter goes to which property and fails.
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
    // Contract + subscriber + consumption point in one query (SQL JOIN). We do not use navigation
    // properties, so the join is written explicitly; the list and single-record endpoints share it.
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
                // Subscriber.DisplayName is not in the database (computed value); it is written out here so it can be translated to SQL.
                SubscriberName = sub.Type == SubscriberType.Individual ? sub.FirstName + " " + sub.LastName : sub.CompanyName!,
                ConsumptionPointId = p.Id,
                DistrictId = p.DistrictId,
                Address = p.Neighborhood + ", " + p.AddressLine,
                CreatedAt = s.CreatedAt,
                TerminatedAt = s.TerminatedAt
            };
    }
}
