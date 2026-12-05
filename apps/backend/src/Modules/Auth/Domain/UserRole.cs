namespace Kcetas.Auth.Domain;

// The user's role (requirement 2.1 actors). Stored by name in the database and in the
// token. What each role can do is defined in one place: the policies in AuthModule
// (AuthPolicies).
public enum UserRole
{
    Admin,                   // everything (including user management)
    Staff,                   // general staff: basic record keeping
    CustomerRepresentative,  // customer representative: subscriber / consumption point / contract applications
    ContractOfficer,         // contract officer: contract approval, security deposit
    MeterReader,             // meter reader: readings, field work order results
    FieldSupervisor,         // field operations supervisor: assigning / cancelling work orders
    BillingSpecialist,       // billing specialist: tariffs, invoice approval/cancellation, reading review
    IntegrationAdmin,        // integration / IT administrator: outbox monitoring, retries
    Auditor                  // auditor: reads everything, changes nothing
}
