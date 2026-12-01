using ClaimGuard.Application.DTOs;

namespace ClaimGuard.Application.Interfaces;

public interface IClaimQueryService
{
    Task<ClaimDto?> GetByClaimNumberAsync(
        string claimNumber,
        string requestedBy,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClaimErrorSummaryDto>> GetRecentErrorsAsync(
        int maxResults,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClaimErrorSummaryDto>> GetRecentFailedClaimsAsync(
        int maxResults,
        CancellationToken cancellationToken = default);
}
