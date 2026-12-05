namespace Kcetas.Auth.Domain;

// Kullanıcının yetkisi. Veritabanında ve token'da adıyla ("Admin", "Staff") durur.
// [Authorize(Roles = nameof(UserRole.Admin))] gibi kullanılır.
public enum UserRole
{
    Admin,  // kullanıcı oluşturabilir, her şeyi yapabilir
    Staff   // saha/ofis personeli
}
