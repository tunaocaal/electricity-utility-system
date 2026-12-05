using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Features.Login;

// Body of the POST /auth/login request. Password length is NOT checked at sign-in: if the rule
// changes later, old passwords must not be locked out.
public sealed record LoginRequest(
    [Required, MaxLength(User.EmailMaxLength)]
    string Email,

    [Required, MaxLength(PasswordRules.MaxLength)]
    string Password);
