namespace ClaimGuard.Application.DTOs;

public sealed record CreateAuditLogRequestDto(
    Guid? ClaimId,
    string Action,
    string PerformedBy,
    string Details);
