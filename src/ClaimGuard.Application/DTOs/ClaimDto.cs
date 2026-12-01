namespace ClaimGuard.Application.DTOs;

public sealed record ClaimDto(
    Guid Id,
    string ClaimNumber,
    Guid PolicyId,
    string PolicyNumber,
    string CustomerName,
    string DeviceModel,
    string RegisteredImei,
    string ReportedImei,
    string IncidentDescription,
    string Status,
    string? ErrorCode,
    string? ErrorDetail,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
