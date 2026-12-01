namespace ClaimGuard.Application.DTOs;

public sealed record ClaimErrorSummaryDto(
    Guid ClaimId,
    string ClaimNumber,
    string PolicyNumber,
    string CustomerName,
    string DeviceModel,
    string ReportedImei,
    string Status,
    string ErrorCode,
    string ErrorDetail,
    DateTime CreatedAtUtc);
