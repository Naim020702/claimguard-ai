using System.ComponentModel;
using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;

namespace ClaimGuard.Application.Tools;

public sealed class ClaimDiagnosticTools
{
    public const string ToolOperatorId = "claimguard-ai-tool";
    public const string GetClaimByNumberToolName = "get_claim_by_number";
    public const string GetRecentFailedClaimsToolName = "get_recent_failed_claims";
    public const string SearchRunbooksToolName = "search_runbooks";
    public const int DefaultRecentFailedLimit = 5;
    public const int DefaultRunbookTopK = 2;

    private readonly IClaimQueryService _claimQueryService;
    private readonly IRunbookSearchService _runbookSearchService;
    private readonly List<string> _invokedTools = new List<string>();

    public ClaimDiagnosticTools(
        IClaimQueryService claimQueryService,
        IRunbookSearchService runbookSearchService)
    {
        ArgumentNullException.ThrowIfNull(claimQueryService);
        ArgumentNullException.ThrowIfNull(runbookSearchService);

        _claimQueryService = claimQueryService;
        _runbookSearchService = runbookSearchService;
    }

    public Guid? LastConsultedClaimId { get; private set; }

    public IReadOnlyList<string> GetInvokedTools()
    {
        return _invokedTools.AsReadOnly();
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

        RecordToolInvocation(GetClaimByNumberToolName);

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

        LastConsultedClaimId = claim.Id;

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
        RecordToolInvocation(GetRecentFailedClaimsToolName);
        return await _claimQueryService.GetRecentFailedClaimsAsync(maxResults, cancellationToken);
    }

    [Description("Busca en los manuales operativos (Runbooks Markdown) el procedimiento oficial de soporte técnico, reglas de negocio, plazos de gracia, pasos de remediación y matriz de escalamiento según el código de error (como ERR_IMEI_MISMATCH, ERR_POLICY_EXPIRED, ERR_DUPLICATE_CLAIM o ERR_COVERAGE_EXCLUDED) o síntoma detectado.")]
    public async Task<IReadOnlyList<RunbookChunkDto>> SearchRunbooksAsync(
        [Description("Consulta técnica o código de error a buscar en los runbooks operativos, por ejemplo 'ERR_IMEI_MISMATCH procedimiento validación factura escalamiento'.")] string query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new ArgumentException("Runbook search query cannot be null or whitespace.", nameof(query));
        }

        RecordToolInvocation(SearchRunbooksToolName);
        return await _runbookSearchService.SearchAsync(query.Trim(), DefaultRunbookTopK, cancellationToken);
    }

    private void RecordToolInvocation(string toolName)
    {
        if (!_invokedTools.Contains(toolName))
        {
            _invokedTools.Add(toolName);
        }
    }
}
