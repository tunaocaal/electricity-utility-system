using Microsoft.EntityFrameworkCore;
using Kcetas.Locations.Domain;

namespace Kcetas.Locations.Infrastructure.Persistence;

public class LocationsDbContext(DbContextOptions<LocationsDbContext> options) : DbContext(options)
{
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<District> Districts => Set<District>();
}
