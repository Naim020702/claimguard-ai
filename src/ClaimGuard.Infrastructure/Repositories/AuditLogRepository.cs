using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Interfaces;
using ClaimGuard.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimGuard.Infrastructure.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly ClaimGuardDbContext _dbContext;

    public AuditLogRepository(ClaimGuardDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditLog);

        await _dbContext.AuditLogs.AddAsync(auditLog, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetByClaimIdAsync(
        Guid claimId,
        CancellationToken cancellationToken = default)
    {
        List<AuditLog> logs = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(auditLog => auditLog.ClaimId == claimId)
            .OrderByDescending(auditLog => auditLog.TimestampUtc)
            .ToListAsync(cancellationToken);

        return logs;
    }

    public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        List<AuditLog> logs = await _dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(auditLog => auditLog.TimestampUtc)
            .Take(maxResults)
            .ToListAsync(cancellationToken);

        return logs;
    }
}
