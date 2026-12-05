namespace Kcetas.Auth.Contracts;

// The question other modules ask about users (e.g. when assigning a work order: "does this staff member exist?").
public interface IUsers
{
    Task<bool> ExistsAsync(Guid userId, CancellationToken ct);
}
