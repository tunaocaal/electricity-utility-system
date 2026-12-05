namespace Kcetas.Auth.Features.Login;

// POST /auth/login isteğinin gövdesi.
public sealed record LoginRequest(string Email, string Password);

// Başarılı girişin cevabı: istemci sonraki isteklerde "Authorization: Bearer <accessToken>" gönderir.
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);
