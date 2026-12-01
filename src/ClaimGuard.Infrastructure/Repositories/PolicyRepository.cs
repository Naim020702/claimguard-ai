using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Interfaces;
using ClaimGuard.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimGuard.Infrastructure.Repositories;

public sealed class PolicyRepository : IPolicyRepository
{
    private readonly ClaimGuardDbContext _dbContext;

    public PolicyRepository(ClaimGuardDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<Policy?> GetByPolicyNumberAsync(
        string policyNumber,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Policies
            .AsNoTracking()
            .FirstOrDefaultAsync(policy => policy.PolicyNumber == policyNumber, cancellationToken);
    }
}
