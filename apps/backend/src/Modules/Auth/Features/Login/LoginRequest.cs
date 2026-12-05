using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Features.Login;

// POST /auth/login isteğinin gövdesi.
// Girişte şifre uzunluğu kontrol EDİLMEZ: kural sonradan değişirse eski şifreler kilitlenmesin.
public sealed record LoginRequest(
    [Required, MaxLength(User.EmailMaxLength)]
    string Email,

    [Required, MaxLength(PasswordRules.MaxLength)]
    string Password);

// Başarılı girişin cevabı: istemci sonraki isteklerde "Authorization: Bearer <accessToken>" gönderir.
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);
