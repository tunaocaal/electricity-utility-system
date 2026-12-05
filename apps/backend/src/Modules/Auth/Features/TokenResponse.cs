namespace Kcetas.Auth.Features;

// Response of login and refresh. accessToken: sent on every request as "Authorization: Bearer
// ..." (15 min). refreshToken: sent only to POST /auth/refresh and /auth/logout (7 days, single
// use).
public sealed record TokenResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
