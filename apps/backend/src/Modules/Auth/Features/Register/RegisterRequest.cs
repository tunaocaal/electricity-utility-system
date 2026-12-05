using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Features.Register;

// Body of the POST /auth/register request (JSON):
//   { "email": "...", "password": "...", "role": "Staff" }
// [ApiController] checks the attributes automatically: if a rule is broken the controller method never runs
// and 400 is returned with a per-field error list.
public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    string Email,

    [Required, MinLength(PasswordRules.MinLength), MaxLength(PasswordRules.MaxLength)]
    string Password,

    // Staff when omitted. An undefined value ("Boss") gives 400 while reading the JSON.
    UserRole Role = UserRole.Staff);
