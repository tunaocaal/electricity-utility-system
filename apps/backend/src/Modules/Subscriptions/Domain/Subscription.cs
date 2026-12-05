namespace Kcetas.Subscriptions.Domain;

// Contract state machine (requirement 3.1, ABN-01..07):
// ||   Create ─┬─ deposit > 0 ─> AwaitingDeposit ──(deposit paid)──┐
//           └─ deposit = 0 ───────────────────────────────────> AwaitingActivation
//   AwaitingActivation ──(installed meter + start index)──> Active
//   Active <──> Suspended   (disconnection / reconnection for debt)
//   any state ──(termination)──> Terminated
// || The "draft" and "waiting for documents" states of the requirement document are not modelled.
public enum SubscriptionStatus
{
    AwaitingDeposit,     // waiting for the security deposit (ABN-03)
    AwaitingActivation,  // deposit done; waiting for an installed meter and the start index (ABN-02)
    Active,              // electricity is used in this subscriber's name; invoices are issued
    Suspended,           // suspended (e.g. disconnected for debt)
    Terminated           // terminated
}

// Subscription contract: a subscriber using the electricity at a consumption point in their own
// name. Subscriber and consumption point are in the same module, so there are REAL foreign keys
// between them. Rule (ABN-01): at most one OPEN (not Terminated) contract per consumption point at
// a time.
public sealed class Subscription
{
    public const decimal MaxSecurityDeposit = 10_000_000m;

    public Guid Id { get; private set; }

    // The number people use (100001...). Assigned by a database sequence; filled on save.
    public long Number { get; private set; }

    public Guid SubscriberId { get; private set; }
    public Guid ConsumptionPointId { get; private set; }

    public SubscriptionStatus Status { get; private set; }

    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    // Security deposit: collateral taken up front in case the subscriber does not pay (TRY). DepositPaidAt is when it was paid.
    public decimal SecurityDeposit { get; private set; }
    public DateTimeOffset? DepositPaidAt { get; private set; }

    // The start index at activation: the first invoice's consumption is calculated from
    // here. The meter and the reading are in the Meters module; only the Id and the value
    // are here (no cross-module FK).
    public DateTimeOffset? ActivatedAt { get; private set; }
    public Guid? StartMeterId { get; private set; }
    public Guid? StartReadingId { get; private set; }
    public decimal? StartReadingValue { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? TerminatedAt { get; private set; }
    public DateTimeOffset? SuspendedAt { get; private set; }

    private Subscription() { }

    public bool IsOpen => Status != SubscriptionStatus.Terminated;

    public static Subscription Create(
        Guid subscriberId,
        Guid consumptionPointId,
        DateOnly startDate,
        decimal securityDeposit,
        Guid createdByUserId,
        DateTimeOffset now)
    {
        if (subscriberId == Guid.Empty)
        {
            throw new ArgumentException("Subscriber is required.", nameof(subscriberId));
        }

        if (consumptionPointId == Guid.Empty)
        {
            throw new ArgumentException("Consumption point is required.", nameof(consumptionPointId));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(securityDeposit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(securityDeposit, MaxSecurityDeposit);

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        return new Subscription
        {
            Id = Guid.CreateVersion7(),
            SubscriberId = subscriberId,
            ConsumptionPointId = consumptionPointId,
            // No deposit required: nothing to wait for.
            Status = securityDeposit > 0 ? SubscriptionStatus.AwaitingDeposit : SubscriptionStatus.AwaitingActivation,
            StartDate = startDate,
            SecurityDeposit = securityDeposit,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // The security deposit was collected (ABN-03).
    public void RecordDepositPayment(DateTimeOffset now)
    {
        Ensure(SubscriptionStatus.AwaitingDeposit, "record a deposit payment");
        DepositPaidAt = now;
        Status = SubscriptionStatus.AwaitingActivation;
    }

    // Activate. startReading: the latest valid reading of the meter installed at the point. The
    // caller getting it from Meters also enforces ABN-02 (no active contract without an
    // installed meter).
    public void Activate(Guid meterId, Guid readingId, decimal readingValue, DateTimeOffset now)
    {
        Ensure(SubscriptionStatus.AwaitingActivation, "activate");

        if (meterId == Guid.Empty || readingId == Guid.Empty)
        {
            throw new ArgumentException("A start reading of the installed meter is required.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(readingValue);

        Status = SubscriptionStatus.Active;
        ActivatedAt = now;
        StartMeterId = meterId;
        StartReadingId = readingId;
        StartReadingValue = readingValue;
    }

    // Suspend after disconnection for debt. Does nothing if already suspended (idempotent).
    public void Suspend(DateTimeOffset now)
    {
        if (Status == SubscriptionStatus.Suspended) return;
        Ensure(SubscriptionStatus.Active, "suspend");
        Status = SubscriptionStatus.Suspended;
        SuspendedAt = now;
    }

    // Active again after reconnection. Does nothing if already active (idempotent).
    public void Resume()
    {
        if (Status == SubscriptionStatus.Active) return;
        Ensure(SubscriptionStatus.Suspended, "resume");
        Status = SubscriptionStatus.Active;
        SuspendedAt = null;
    }

    // Termination. A contract that was never activated can also be terminated (withdrawn).
    // Returns: was the contract Active/Suspended before termination (should the consumption
    // point become passive).
    public bool Terminate(DateOnly endDate, DateTimeOffset now)
    {
        if (Status == SubscriptionStatus.Terminated)
        {
            throw new InvalidOperationException("The subscription is already terminated.");
        }

        if (endDate < StartDate)
        {
            throw new ArgumentOutOfRangeException(nameof(endDate), "End date cannot be before the start date.");
        }

        var wasInUse = Status is SubscriptionStatus.Active or SubscriptionStatus.Suspended;

        Status = SubscriptionStatus.Terminated;
        EndDate = endDate;
        TerminatedAt = now;

        return wasInUse;
    }

    private void Ensure(SubscriptionStatus expected, string action)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException($"Cannot {action} while the subscription is {Status}.");
        }
    }
}
