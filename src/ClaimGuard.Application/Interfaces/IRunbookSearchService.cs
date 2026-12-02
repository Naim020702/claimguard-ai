using ClaimGuard.Application.DTOs;

namespace ClaimGuard.Application.Interfaces;

public interface IRunbookSearchService
{
    Task<IReadOnlyList<RunbookChunkDto>> SearchAsync(
        string query,
        int topK = 2,
        CancellationToken cancellationToken = default);
}
