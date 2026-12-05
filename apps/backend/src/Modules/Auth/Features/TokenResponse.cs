namespace Kcetas.Auth.Features;

// Login ve refresh'in cevabı.
// accessToken: her istekte "Authorization: Bearer ..." (15 dk).
// refreshToken: sadece POST /auth/refresh ve /auth/logout'a gönderilir (7 gün, tek kullanımlık).
public sealed record TokenResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
