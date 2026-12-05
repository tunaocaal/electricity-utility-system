namespace Kcetas.Meters.Domain;

// Reading type (requirement 5.1.1): each affects the invoice differently.
public enum ReadingType
{
    Initial,        // initial reading: start of a new contract / meter installation (base index)
    Periodic,       // routine period reading
    Final,          // final reading: termination, before removal
    Disconnection,  // the index at the moment of disconnection
    MeterChange     // meter replacement (final index of the old meter / initial index of the new one)
}

// Where the reading came from.
public enum ReadingSource
{
    Manual,   // field staff
    Remote    // remote reading similar to AMR (automatic meter reading system)
}

// Reading status (requirement 3.1). Only Approved readings go into invoices.
public enum ReadingStatus
{
    PendingReview,  // anomaly: someone must look at it
    Approved,       // can be used for billing
    Rejected,       // wrong reading: not used in any calculation
    Billed          // billed (marked by the billing module)
}

// Why the meter could not be read (Value is empty then).
public enum UnreadableReason
{
    PremisesLocked,   // door/building locked, nobody home
    NoAccess,         // the meter cannot be reached (panel closed, too high...)
    MeterDamaged,     // meter broken / display unreadable
    DangerousAnimal,  // dog etc.
    Other
}
