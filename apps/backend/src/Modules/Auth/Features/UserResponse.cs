using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Features;

// The user as it leaves the API. PasswordHash is deliberately ABSENT: a field
// it does not have cannot end up in the JSON by mistake.
public sealed record UserResponse(Guid Id, string Email, UserRole Role, DateTimeOffset CreatedAt);
