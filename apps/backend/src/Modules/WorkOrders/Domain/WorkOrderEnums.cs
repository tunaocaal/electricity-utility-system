namespace Kcetas.WorkOrders.Domain;

// Work order type.
public enum WorkOrderType
{
    MeterInstallation,  // meter installation
    MeterReplacement,   // meter replacement
    MeterRemoval,       // meter removal
    Disconnection,      // disconnection for debt (5.3)
    Reconnection,       // reconnection after payment (5.3)
    FinalReading        // final reading after termination (ABN-06); the closing invoice on completion
}

// State machine (requirement 3.1):
//   Open --(assign)--> Assigned --(went to the field)--> InProgress --(result)--> Completed
//                                                                    \--(could not)--> Failed
//   Open / Assigned --(cancel)--> Cancelled
public enum WorkOrderStatus
{
    Open,
    Assigned,
    InProgress,
    Completed,
    Failed,
    Cancelled
}

public enum WorkOrderPriority
{
    Low,
    Normal,
    High,
    Urgent
}

// Reason for replacement / removal (requirement 5.2.2).
public enum WorkOrderReason
{
    Fault,                // fault
    PeriodicReplacement,  // periodic replacement (inspection period expired)
    CapacityChange,       // power/capacity change
    Objection,            // consumer objection
    SealProblem,          // seal problem
    MeterTypeChange,      // meter type change (e.g. moving to a smart meter)
    Termination,          // contract termination / the premises are closing
    Other
}
