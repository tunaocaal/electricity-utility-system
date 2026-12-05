using System.Security.Claims;

namespace Kcetas.Auth.Contracts;

// Rol adları. Adlar Auth'taki UserRole enum'uyla aynı olmalı (bkz. Auth testleri).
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

    // KVKK (ABN-04, 7.2): kişisel veriyi maskesiz görebilenler. Okuma personeli ve denetçi GÖREMEZ
    // ("sayaç okuma personeli gereksiz kimlik bilgilerini görmemelidir").
    public static readonly string[] PersonalDataViewers = [Admin, CustomerRepresentative, ContractOfficer];

    public static bool CanViewPersonalData(this ClaimsPrincipal user) => PersonalDataViewers.Any(user.IsInRole);
}

// Yetki politikaları: diğer modüller [Authorize(Policy = AuthPolicies.X)] yazar, rol adı yazmaz.
// Hangi rolün hangi politikaya girdiği AuthModule'de tanımlı (tek yer).
public static class AuthPolicies
{
    public const string ManageUsers = "ManageUsers";
    public const string ManageMeterInstallations = "ManageMeterInstallations";  // iş emri dışı doğrudan takma/sökme
    public const string ReviewReadings = "ReviewReadings";
    public const string ManageWorkOrders = "ManageWorkOrders";                  // ata / iptal
    public const string ManageInvoices = "ManageInvoices";                      // onay / iptal
    public const string RecordPayments = "RecordPayments";                      // tahsilat girişi (borç kapatır, açmanın önünü açar)
    public const string ManageTariffs = "ManageTariffs";
    public const string ManageParameters = "ManageParameters";
    public const string ManageComplaints = "ManageComplaints";
    public const string ViewComplaints = "ViewComplaints";
    public const string ManageIntegrations = "ManageIntegrations";
    public const string ViewAuditLog = "ViewAuditLog";
    public const string ViewReports = "ViewReports";
    public const string ManageSubscriberProtection = "ManageSubscriberProtection";   // SAH-07 kesme koruması
}
