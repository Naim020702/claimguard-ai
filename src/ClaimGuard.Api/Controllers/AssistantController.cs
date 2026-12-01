using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClaimGuard.Api.Controllers;

[ApiController]
[Route("api/assistant")]
[Produces("application/json")]
public sealed class AssistantController : ControllerBase
{
    private readonly IClaimAssistantService _claimAssistantService;

    public AssistantController(IClaimAssistantService claimAssistantService)
    {
        ArgumentNullException.ThrowIfNull(claimAssistantService);
        _claimAssistantService = claimAssistantService;
    }

    [HttpPost("diagnose")]
    [ProducesResponseType(typeof(DiagnoseClaimResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DiagnoseClaimResponseDto>> Diagnose(
        [FromBody] DiagnoseClaimRequestDto? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid diagnostic question.",
                Detail = "The 'question' field is required and cannot be empty.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            DiagnoseClaimResponseDto response = await _claimAssistantService.DiagnoseAsync(
                request,
                cancellationToken);

            return Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "AI Assistant configuration unavailable.",
                Detail = exception.Message,
                Status = StatusCodes.Status503ServiceUnavailable
            });
        }
    }
}
