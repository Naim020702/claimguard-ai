using ClaimGuard.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClaimGuard.Infrastructure.Persistence;

public sealed class ClaimGuardDbContext : DbContext
{
    public ClaimGuardDbContext(DbContextOptions<ClaimGuardDbContext> options)
        : base(options)
    {
    }

    public DbSet<Policy> Policies => Set<Policy>();

    public DbSet<Claim> Claims => Set<Claim>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimGuardDbContext).Assembly);
    }
}
