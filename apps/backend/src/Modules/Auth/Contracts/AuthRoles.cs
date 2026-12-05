using System.Security.Claims;

namespace Kcetas.Auth.Contracts;

// Rol adları ve "kim neyi görebilir" kararları. Diğer modüller rol ADLARINA değil bu yardımcılara
// bakar: hangi rolün kişisel veri göreceği değişirse sadece burası değişir.
// Adlar Auth'taki UserRole enum'uyla aynı olmalı (bkz. Auth testleri).
public static class AuthRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";

    // KVKK: TCKN/VKN, telefon, e-posta gibi kişisel verileri maskesiz görebilir mi?
    // Şimdilik sadece Admin; roller genişleyince (müşteri temsilcisi vb.) burası güncellenecek.
    public static bool CanViewPersonalData(this ClaimsPrincipal user) => user.IsInRole(Admin);
}
