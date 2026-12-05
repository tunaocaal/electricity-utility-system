namespace Kcetas.Auth.Features.Register;

// POST /auth/register isteğinin gövdesi (JSON): { "email": "...", "password": "..." }
public sealed record RegisterRequest(string Email, string Password);
