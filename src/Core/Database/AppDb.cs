using Leitstelle.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Leitstelle.Core.Database;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Emergency> Emergencies => Set<Emergency>();
    public DbSet<Shift> Shifts => Set<Shift>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var emergency = model.Entity<Emergency>();
        emergency.ComplexProperty(e => e.Place);
        emergency.Property(e => e.Status).HasConversion<string>();

        var vehicle = model.Entity<Vehicle>();
        vehicle.ComplexProperty(v => v.Station);
        vehicle.ComplexProperty(v => v.Position);
        vehicle.ComplexProperty(v => v.Destination);
        vehicle.ComplexCollection(v => v.Route, route => route.ToJson());

        emergency.Property(e => e.Status).IsConcurrencyToken();
        vehicle.Property(v => v.Version).IsConcurrencyToken();

        model.Entity<Shift>().Property(s => s.Type).HasConversion<string>();
    }
}
