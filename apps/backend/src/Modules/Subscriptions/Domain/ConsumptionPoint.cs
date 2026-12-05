using Kcetas.Subscriptions.Contracts;
namespace Kcetas.Subscriptions.Domain;

// Lifecycle of a consumption point (requirement document 3.1).
//   PendingConnection --(connection approved)--> Connectable --(contract active)--> Active
//   Active --(contract terminated)--> Passive --(new contract active)--> Active
//   PendingConnection / Connectable / Passive --(close)--> Closed (final state)
public enum ConsumptionPointStatus
{
    PendingConnection,  // pending connection: recorded, connection to the grid not approved yet
    Connectable,        // connectable: a contract can be made
    Active,             // has an active contract
    Passive,            // contract ended, waiting for a new contract
    Closed              // closed (demolition, merger...): never used again
}

// Consumption point (installation): the physical place where electricity is used, i.e. an
// address. The meter is installed here and the subscription contract is made for it; the point
// stays the same when the tenant changes.
public sealed class ConsumptionPoint
{
    public const int UniqueCodeMaxLength = 20;
    public const int NeighborhoodMaxLength = 100;
    public const int BuildingNoMaxLength = 20;
    public const int UnitNoMaxLength = 20;
    public const int AddressLineMaxLength = 500;
    public const decimal MaxConnectionPowerKw = 100_000m;

    public Guid Id { get; private set; }

    // Unique code: the code the distribution company gives every consumption point (PYS record,
    // integrations). If it comes from outside it is stored; otherwise the database generates it from a
    // sequence (null in Create, filled on save). It NEVER changes once assigned: there is no method that
    // changes it.
    public string UniqueCode { get; private set; } = null!;

    public ConsumptionPointStatus Status { get; private set; }

    // When the connection was approved: contracts at this point cannot start before this date (ABN-07).
    public DateTimeOffset? ConnectionApprovedAt { get; private set; }

    // The district in the Locations module. Another module, so no foreign key;
    // its existence is checked with IDistricts on creation.
    public int DistrictId { get; private set; }

    public string Neighborhood { get; private set; } = "";
    public string? BuildingNo { get; private set; }
    public string? UnitNo { get; private set; }
    public string AddressLine { get; private set; } = "";

    // For field planning/routing; optional, but both are given together.
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }

    // Contract power (kW): the maximum power this point can draw from the grid.
    public decimal ConnectionPowerKw { get; private set; }

    public ConsumerGroup ConsumerGroup { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private ConsumptionPoint() { }

    public static ConsumptionPoint Create(
        string? uniqueCode,
        int districtId,
        string neighborhood,
        string? buildingNo,
        string? unitNo,
        string addressLine,
        decimal? latitude,
        decimal? longitude,
        decimal connectionPowerKw,
        ConsumerGroup consumerGroup,
        Guid createdByUserId,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(districtId);

        neighborhood = Required(neighborhood, NeighborhoodMaxLength, nameof(neighborhood));
        buildingNo = Optional(buildingNo, BuildingNoMaxLength, nameof(buildingNo));
        unitNo = Optional(unitNo, UnitNoMaxLength, nameof(unitNo));
        addressLine = Required(addressLine, AddressLineMaxLength, nameof(addressLine));

        uniqueCode = Optional(uniqueCode, UniqueCodeMaxLength, nameof(uniqueCode))?.ToUpperInvariant();

        if (latitude is null != longitude is null)
        {
            throw new ArgumentException("Latitude and longitude must be given together.", nameof(latitude));
        }

        if (latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(connectionPowerKw);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(connectionPowerKw, MaxConnectionPowerKw);

        if (!Enum.IsDefined(consumerGroup))
        {
            throw new ArgumentOutOfRangeException(nameof(consumerGroup));
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        return new ConsumptionPoint
        {
            Id = Guid.CreateVersion7(),
            UniqueCode = uniqueCode!,
            Status = ConsumptionPointStatus.PendingConnection,
            DistrictId = districtId,
            Neighborhood = neighborhood,
            BuildingNo = buildingNo,
            UnitNo = unitNo,
            AddressLine = addressLine,
            Latitude = latitude,
            Longitude = longitude,
            ConnectionPowerKw = connectionPowerKw,
            ConsumerGroup = consumerGroup,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // Can a new contract be made? (Active already has a contract, Closed is closed.)
    public bool CanStartSubscription => Status is ConsumptionPointStatus.Connectable or ConsumptionPointStatus.Passive;

    // Connection approved (site survey / technical suitability).
    public void ApproveConnection(DateTimeOffset now)
    {
        Transition(ConsumptionPointStatus.Connectable, ConsumptionPointStatus.PendingConnection);
        ConnectionApprovedAt = now;
    }

    // The contract became active. Only the subscription flow calls this.
    public void Activate()
    {
        Transition(ConsumptionPointStatus.Active, ConsumptionPointStatus.Connectable, ConsumptionPointStatus.Passive);
    }

    // The contract was terminated.
    public void Deactivate()
    {
        Transition(ConsumptionPointStatus.Passive, ConsumptionPointStatus.Active);
    }

    // A point with an active contract cannot be closed (terminate first).
    public void Close()
    {
        Transition(ConsumptionPointStatus.Closed,
            ConsumptionPointStatus.PendingConnection, ConsumptionPointStatus.Connectable, ConsumptionPointStatus.Passive);
    }

    // The state machine in one place: "to" can only be reached from the states in the "from" list.
    private void Transition(ConsumptionPointStatus to, params ConsumptionPointStatus[] from)
    {
        if (!from.Contains(Status))
        {
            throw new InvalidOperationException($"Consumption point cannot go from {Status} to {to}.");
        }

        Status = to;
    }

    private static string Required(string value, int maxLength, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        value = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value.Length, maxLength, paramName);
        return value;
    }

    private static string? Optional(string? value, int maxLength, string paramName)
    {
        return string.IsNullOrWhiteSpace(value) ? null : Required(value, maxLength, paramName);
    }
}
