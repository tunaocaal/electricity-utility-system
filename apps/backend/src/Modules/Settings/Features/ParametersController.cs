using Kcetas.Auth.Contracts;
using Kcetas.Settings.Domain;
using Kcetas.Settings.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Settings.Features;

public sealed record ParameterResponse(
    string Key, decimal Value, decimal Default, decimal Min, decimal Max, bool IsInteger, string Description,
    DateTimeOffset? UpdatedAt, Guid? UpdatedByUserId);

public sealed record UpdateParameterRequest(decimal Value);

// GET /parameters: bütün personel görür. PUT /parameters/{key}: sadece Admin. Değişiklik audit log'a düşer.
[ApiController]
[Route("parameters")]
[Authorize]
public class ParametersController(SettingsDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var rows = await db.Parameters.AsNoTracking().ToDictionaryAsync(x => x.Key, ct);
        return Ok(ParameterKeys.All.Select(d => From(d, rows.GetValueOrDefault(d.Key))).ToList());
    }

    [HttpPut("{key}")]
    [Authorize(Policy = AuthPolicies.ManageParameters)]
    public async Task<IActionResult> Update(string key, UpdateParameterRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();
        if (ParameterKeys.Find(key) is not { } definition) return NotFound();

        var parameter = await db.Parameters.FirstOrDefaultAsync(x => x.Key == key, ct);
        if (parameter is null)
        {
            parameter = Parameter.Create(definition);
            db.Parameters.Add(parameter);
        }

        try
        {
            parameter.Update(definition, request.Value, userId, clock.GetUtcNow());
        }
        catch (ArgumentException e)
        {
            ModelState.AddModelError(nameof(request.Value), e.Message);
            return ValidationProblem(ModelState);
        }

        await db.SaveChangesAsync(ct);
        return Ok(From(definition, parameter));
    }

    private static ParameterResponse From(ParameterDefinition d, Parameter? p) =>
        new(d.Key, p?.Value ?? d.Default, d.Default, d.Min, d.Max, d.IsInteger, d.Description, p?.UpdatedAt, p?.UpdatedByUserId);
}
