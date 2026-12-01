using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Enums;
using ClaimGuard.Domain.Interfaces;
using ClaimGuard.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimGuard.Infrastructure.Repositories;

public sealed class ClaimRepository : IClaimRepository
{
    private readonly ClaimGuardDbContext _dbContext;

    public ClaimRepository(ClaimGuardDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<Claim?> GetByClaimNumberAsync(
        string claimNumber,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Claims
            .AsNoTracking()
            .Include(claim => claim.Policy)
            .FirstOrDefaultAsync(claim => claim.ClaimNumber == claimNumber, cancellationToken);
    }

    public async Task<IReadOnlyList<Claim>> GetRecentErrorsAsync(
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        List<Claim> errorClaims = await _dbContext.Claims
            .AsNoTracking()
            .Include(claim => claim.Policy)
            .Where(claim => claim.Status == ClaimStatus.ErrorValidation)
            .OrderByDescending(claim => claim.CreatedAtUtc)
            .Take(maxResults)
            .ToListAsync(cancellationToken);

        return errorClaims;
    }

    public async Task<IReadOnlyList<Claim>> GetRecentFailedClaimsAsync(
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        List<Claim> failedClaims = await _dbContext.Claims
            .AsNoTracking()
            .Include(claim => claim.Policy)
            .Where(claim => claim.Status == ClaimStatus.ErrorValidation || claim.Status == ClaimStatus.Rejected)
            .OrderByDescending(claim => claim.CreatedAtUtc)
            .Take(maxResults)
            .ToListAsync(cancellationToken);

        return failedClaims;
    }
}
