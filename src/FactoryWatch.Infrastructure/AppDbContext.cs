using FactoryWatch.Domain;
using Microsoft.EntityFrameworkCore;

namespace FactoryWatch.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Reading> Readings => Set<Reading>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Reading>().HasIndex(r => new { r.SensorId, r.Timestamp });
        b.Entity<Reading>().Property(r => r.SensorId).HasMaxLength(64);
    }
}
