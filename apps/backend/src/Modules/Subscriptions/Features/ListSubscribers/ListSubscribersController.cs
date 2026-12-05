using Kcetas.Auth.Contracts;
using System.ComponentModel.DataAnnotations;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.ListSubscribers;

// GET /subscribers?search=ahmet&type=Individual&page=1&pageSize=20
// search: an exact tax number / national id match for a 10-11 digit number; otherwise text in the first name, last name or company name.
[ApiController]
[Route("subscribers")]
[Authorize]
public class ListSubscribersController(SubscriptionsDbContext db) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<SubscriberPage>(200)]
    public async Task<IActionResult> List(
        [FromQuery, MaxLength(100)] string? search,
        [FromQuery] SubscriberType? type,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Subscribers.AsNoTracking();

        if (type is not null)
        {
            query = query.Where(x => x.Type == type);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            if (search.All(char.IsAsciiDigit) && search.Length is 10 or 11)
            {
                query = query.Where(x => x.NationalId == search || x.TaxNumber == search);
            }
            else
            {
                // ILIKE: case-insensitive LIKE in Postgres. % and _ from the user are escaped so
                // they are not wildcards.
                var pattern = "%" + search.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";

                // The escape character is given explicitly as "\\": by default Npgsql emits ESCAPE '' (escaping off), and then
                // the "\%" above would be searched literally. The search is fast with the trigram index (see the
                // AddSubscriberSearchIndex migration).
                query = query.Where(x =>
                    EF.Functions.ILike(x.FirstName + " " + x.LastName, pattern, @"\") ||
                    EF.Functions.ILike(x.CompanyName!, pattern, @"\"));
            }
        }

        var canView = User.CanViewPersonalData();
        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new SubscriberPage(items.Select(x => SubscriberResponse.From(x, canView)).ToList(), page, pageSize, total));
    }
}

public sealed record SubscriberPage(IReadOnlyList<SubscriberResponse> Items, int Page, int PageSize, int Total);
