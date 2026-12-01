using ClaimGuard.Domain.Entities;

namespace ClaimGuard.Domain.Interfaces;

public interface IClaimRepository
{
    Task<Claim?> GetByClaimNumberAsync(string claimNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Claim>> GetRecentErrorsAsync(int maxResults, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Claim>> GetRecentFailedClaimsAsync(int maxResults, CancellationToken cancellationToken = default);
}
