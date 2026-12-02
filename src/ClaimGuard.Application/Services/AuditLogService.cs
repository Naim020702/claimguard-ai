using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Interfaces;

namespace ClaimGuard.Application.Services;

public sealed class AuditLogService : IAuditLogService
{
    public const int MinAuditResults = 1;
    public const int MaxAuditResults = 100;

    private readonly IAuditLogRepository _auditLogRepository;
    private readonly TimeProvider _timeProvider;

    public AuditLogService(IAuditLogRepository auditLogRepository, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(auditLogRepository);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _auditLogRepository = auditLogRepository;
        _timeProvider = timeProvider;
    }

    public async Task<AuditLogDto> RecordAsync(
        CreateAuditLogRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Action, nameof(request.Action));
        ArgumentException.ThrowIfNullOrWhiteSpace(request.PerformedBy, nameof(request.PerformedBy));
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Details, nameof(request.Details));

        DateTime timestampUtc = _timeProvider.GetUtcNow().UtcDateTime;

        AuditLog auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            ClaimId = request.ClaimId,
            Action = request.Action.Trim(),
            PerformedBy = request.PerformedBy.Trim(),
            Details = request.Details.Trim(),
            TimestampUtc = timestampUtc
        };

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);

        return MapToDto(auditLog);
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetByClaimIdAsync(
        Guid claimId,
        CancellationToken cancellationToken = default)
    {
        if (claimId == Guid.Empty)
        {
            throw new ArgumentException("Claim identifier cannot be empty.", nameof(claimId));
        }

        IReadOnlyList<AuditLog> auditLogs = await _auditLogRepository.GetByClaimIdAsync(claimId, cancellationToken);
        List<AuditLogDto> result = new List<AuditLogDto>(auditLogs.Count);

        foreach (AuditLog auditLog in auditLogs)
        {
            result.Add(MapToDto(auditLog));
        }

        return result;
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetRecentAsync(
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        if (maxResults < MinAuditResults || maxResults > MaxAuditResults)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxResults),
                maxResults,
                $"The maximum number of audit log entries must be between {MinAuditResults} and {MaxAuditResults}.");
        }

        IReadOnlyList<AuditLog> auditLogs = await _auditLogRepository.GetRecentAsync(maxResults, cancellationToken);
        List<AuditLogDto> result = new List<AuditLogDto>(auditLogs.Count);

        foreach (AuditLog auditLog in auditLogs)
        {
            result.Add(MapToDto(auditLog));
        }

        return result;
    }

    private static AuditLogDto MapToDto(AuditLog auditLog)
    {
        return new AuditLogDto(
            auditLog.Id,
            auditLog.ClaimId,
            auditLog.Action,
            auditLog.PerformedBy,
            auditLog.Details,
            auditLog.TimestampUtc);
    }
}
