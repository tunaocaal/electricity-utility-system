using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Features;

// API'den dışarı çıkan kullanıcı. PasswordHash bilerek YOK:
// tutamadığı alanı yanlışlıkla JSON'a da yazamaz.
public sealed record UserResponse(Guid Id, string Email, UserRole Role, DateTimeOffset CreatedAt);
