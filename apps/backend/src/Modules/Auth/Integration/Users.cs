using Kcetas.Auth.Contracts;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Integration;

internal sealed class Users(AuthDbContext db) : IUsers
{
    public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => db.Users.AnyAsync(x => x.Id == userId, ct);
}
