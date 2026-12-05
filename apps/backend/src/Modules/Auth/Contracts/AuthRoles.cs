using System.Security.Claims;

namespace Kcetas.Auth.Contracts;

// Role names. They must match the UserRole enum in Auth (see the Auth tests).
public static class AuthRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string CustomerRepresentative = "CustomerRepresentative";
    public const string ContractOfficer = "ContractOfficer";
    public const string MeterReader = "MeterReader";
    public const string FieldSupervisor = "FieldSupervisor";
    public const string BillingSpecialist = "BillingSpecialist";
    public const string IntegrationAdmin = "IntegrationAdmin";
    public const string Auditor = "Auditor";

    // KVKK (ABN-04, 7.2): roles that see personal data unmasked. Meter readers and auditors CANNOT
    // ("meter reading staff should not see unnecessary identity information").
    public static readonly string[] PersonalDataViewers = [Admin, CustomerRepresentative, ContractOfficer];

    public static bool CanViewPersonalData(this ClaimsPrincipal user) => PersonalDataViewers.Any(user.IsInRole);
}

// Authorization policies: other modules write [Authorize(Policy = AuthPolicies.X)], not role
// names. Which role belongs to which policy is defined in AuthModule (one place).
public static class AuthPolicies
{
    public const string ManageUsers = "ManageUsers";
    public const string ManageMeterInstallations = "ManageMeterInstallations";  // direct install/removal outside work orders
    public const string ReviewReadings = "ReviewReadings";
    public const string ManageWorkOrders = "ManageWorkOrders";                  // assign / cancel
    public const string ManageInvoices = "ManageInvoices";                      // approve / cancel
    public const string RecordPayments = "RecordPayments";                      // payment entry (settles debt, unblocks reconnection)
    public const string ManageTariffs = "ManageTariffs";
    public const string ManageParameters = "ManageParameters";
    public const string ManageComplaints = "ManageComplaints";
    public const string ViewComplaints = "ViewComplaints";
    public const string ManageIntegrations = "ManageIntegrations";
    public const string ViewAuditLog = "ViewAuditLog";
    public const string ViewReports = "ViewReports";
    public const string ManageSubscriberProtection = "ManageSubscriberProtection";   // SAH-07 disconnection protection
}
