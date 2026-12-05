using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Features.Register;

// POST /auth/register isteğinin gövdesi (JSON): { "email": "...", "password": "...", "role": "Staff" }
// Attribute'lar [ApiController] tarafından otomatik kontrol edilir: kural bozulursa
// controller metodu hiç çalışmaz, alan alan hata listesiyle 400 döner.
public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    string Email,

    [Required, MinLength(PasswordRules.MinLength), MaxLength(PasswordRules.MaxLength)]
    string Password,

    // Verilmezse Staff. Tanımsız bir değer ("Boss") JSON okunurken 400 olur.
    UserRole Role = UserRole.Staff);
