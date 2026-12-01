using ClaimGuard.Application.DTOs;

namespace ClaimGuard.Application.Interfaces;

public interface IClaimAssistantService
{
    Task<DiagnoseClaimResponseDto> DiagnoseAsync(
        DiagnoseClaimRequestDto request,
        CancellationToken cancellationToken = default);
}
