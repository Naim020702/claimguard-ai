using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClaimGuard.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Produces("application/json")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;

    public AuditLogsController(IAuditLogService auditLogService)
    {
        ArgumentNullException.ThrowIfNull(auditLogService);
        _auditLogService = auditLogService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> GetRecent(
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<AuditLogDto> auditLogs =
                await _auditLogService.GetRecentAsync(limit, cancellationToken);

            return Ok(auditLogs);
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
}
