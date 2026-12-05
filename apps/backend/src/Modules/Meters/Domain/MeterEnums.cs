namespace Kcetas.Meters.Domain;

// The meter's phase type. Stored by name in the database.
public enum MeterPhase
{
    SinglePhase,  // single phase (residential)
    ThreePhase    // three phase (business, industry)
}

// The meter's lifecycle. Every new meter starts in stock.
public enum MeterStatus
{
    InStock,         // depoda
    Installed,       // installed at a consumption point
    PendingReplace,  // waiting for replacement
    Removed,         // removed
    Faulty,          // faulty
    Retired          // scrapped / cancelled
}
