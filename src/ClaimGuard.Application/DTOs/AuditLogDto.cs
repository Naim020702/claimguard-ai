namespace ClaimGuard.Application.DTOs;

public sealed record AuditLogDto(
    Guid Id,
    Guid? ClaimId,
    string Action,
    string PerformedBy,
    string Details,
    DateTime TimestampUtc);
