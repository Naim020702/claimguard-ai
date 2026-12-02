using ClaimGuard.Application.DTOs;

namespace ClaimGuard.Application.Interfaces;

public interface IAuditLogService
{
    Task<AuditLogDto> RecordAsync(
        CreateAuditLogRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLogDto>> GetByClaimIdAsync(
        Guid claimId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLogDto>> GetRecentAsync(
        int maxResults,
        CancellationToken cancellationToken = default);
}
