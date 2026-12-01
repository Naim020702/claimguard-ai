using System.ComponentModel;
using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;

namespace ClaimGuard.Application.Tools;

public sealed class ClaimDiagnosticTools
{
    public const string ToolOperatorId = "claimguard-ai-tool";
    public const int DefaultRecentFailedLimit = 5;

    private readonly IClaimQueryService _claimQueryService;

    public ClaimDiagnosticTools(IClaimQueryService claimQueryService)
    {
        ArgumentNullException.ThrowIfNull(claimQueryService);
        _claimQueryService = claimQueryService;
    }

    [Description("Consulta en SQL Server los datos completos de un reclamo o garantía por su número único (por ejemplo CLM-2026-0002), incluyendo la póliza asociada, cliente, modelo del equipo, IMEI registrado versus reportado, estado actual y código de error técnico.")]
    public async Task<ClaimDiagnosticLookupDto> GetClaimByNumberAsync(
        [Description("Número único del reclamo a consultar, por ejemplo CLM-2026-0002.")] string claimNumber,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(claimNumber))
        {
            throw new ArgumentException("Claim number cannot be null or whitespace.", nameof(claimNumber));
        }

        string normalizedClaimNumber = claimNumber.Trim().ToUpperInvariant();

        ClaimDto? claim = await _claimQueryService.GetByClaimNumberAsync(
            normalizedClaimNumber,
            ToolOperatorId,
            cancellationToken);

        if (claim is null)
        {
            return new ClaimDiagnosticLookupDto(
                false,
                normalizedClaimNumber,
                $"No existe ningún reclamo registrado en SQL Server con el número '{normalizedClaimNumber}'.",
                null);
        }

        return new ClaimDiagnosticLookupDto(
            true,
            claim.ClaimNumber,
            $"Reclamo '{claim.ClaimNumber}' localizado con estado '{claim.Status}'.",
            claim);
    }

    [Description("Consulta en SQL Server los últimos reclamos fallidos en estado ErrorValidation o Rejected, ordenados desde el más reciente, incluyendo póliza, equipo, código de error técnico y detalle del rechazo o falla de validación.")]
    public async Task<IReadOnlyList<ClaimErrorSummaryDto>> GetRecentFailedClaimsAsync(
        [Description("Cantidad máxima de reclamos fallidos a devolver (entre 1 y 100, por defecto 5).")] int maxResults = DefaultRecentFailedLimit,
        CancellationToken cancellationToken = default)
    {
        return await _claimQueryService.GetRecentFailedClaimsAsync(maxResults, cancellationToken);
    }
}
