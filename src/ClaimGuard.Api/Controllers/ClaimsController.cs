using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClaimGuard.Api.Controllers;

[ApiController]
[Route("api/claims")]
[Produces("application/json")]
public sealed class ClaimsController : ControllerBase
{
    private const string DefaultApiOperator = "api-client";

    private readonly IClaimQueryService _claimQueryService;
    private readonly IAuditLogService _auditLogService;

    public ClaimsController(
        IClaimQueryService claimQueryService,
        IAuditLogService auditLogService)
    {
        ArgumentNullException.ThrowIfNull(claimQueryService);
        ArgumentNullException.ThrowIfNull(auditLogService);

        _claimQueryService = claimQueryService;
        _auditLogService = auditLogService;
    }

    [HttpGet("{claimNumber}")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClaimDto>> GetByClaimNumber(
        [FromRoute] string claimNumber,
        [FromHeader(Name = "X-Operator-Id")] string? operatorId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(claimNumber))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid claim number.",
                Detail = "The claim number parameter cannot be empty.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        string effectiveOperator = string.IsNullOrWhiteSpace(operatorId)
            ? DefaultApiOperator
            : operatorId;

        ClaimDto? claim = await _claimQueryService.GetByClaimNumberAsync(
            claimNumber,
            effectiveOperator,
            cancellationToken);

        if (claim is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Claim not found.",
                Detail = $"No claim exists with number '{claimNumber.Trim().ToUpperInvariant()}'.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(claim);
    }

    [HttpGet("errors/recent")]
    [ProducesResponseType(typeof(IReadOnlyList<ClaimErrorSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ClaimErrorSummaryDto>>> GetRecentErrors(
        [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<ClaimErrorSummaryDto> recentErrors =
                await _claimQueryService.GetRecentErrorsAsync(limit, cancellationToken);

            return Ok(recentErrors);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid limit parameter.",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpGet("{claimId:guid}/audit-logs")]
    [ProducesResponseType(typeof(IReadOnlyList<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> GetAuditLogsByClaimId(
        [FromRoute] Guid claimId,
        CancellationToken cancellationToken = default)
    {
        if (claimId == Guid.Empty)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid claim identifier.",
                Detail = "The claim identifier cannot be an empty GUID.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        IReadOnlyList<AuditLogDto> auditLogs =
            await _auditLogService.GetByClaimIdAsync(claimId, cancellationToken);

        return Ok(auditLogs);
    }
}
