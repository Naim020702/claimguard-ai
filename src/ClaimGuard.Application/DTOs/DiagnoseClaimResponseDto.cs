namespace ClaimGuard.Application.DTOs;

public sealed record DiagnoseClaimResponseDto(
    string Answer,
    DateTime TimestampUtc);
