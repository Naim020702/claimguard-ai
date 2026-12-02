using ClaimGuard.Domain.Entities;

namespace ClaimGuard.Domain.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetByClaimIdAsync(Guid claimId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetRecentAsync(int maxResults, CancellationToken cancellationToken = default);
}
