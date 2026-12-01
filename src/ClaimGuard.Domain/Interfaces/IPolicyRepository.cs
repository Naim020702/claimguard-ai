using ClaimGuard.Domain.Entities;

namespace ClaimGuard.Domain.Interfaces;

public interface IPolicyRepository
{
    Task<Policy?> GetByPolicyNumberAsync(string policyNumber, CancellationToken cancellationToken = default);
}
