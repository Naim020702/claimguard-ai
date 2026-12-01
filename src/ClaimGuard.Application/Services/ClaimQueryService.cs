using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Interfaces;

namespace ClaimGuard.Application.Services;

public sealed class ClaimQueryService : IClaimQueryService
{
    public const string ClaimFoundAuditAction = "CLAIM_QUERY_FOUND";
    public const string ClaimNotFoundAuditAction = "CLAIM_QUERY_NOT_FOUND";
    public const string DefaultOperator = "system-api";
    public const int MinErrorResults = 1;
    public const int MaxErrorResults = 100;

    private readonly IClaimRepository _claimRepository;
    private readonly IAuditLogService _auditLogService;

    public ClaimQueryService(IClaimRepository claimRepository, IAuditLogService auditLogService)
    {
        ArgumentNullException.ThrowIfNull(claimRepository);
        ArgumentNullException.ThrowIfNull(auditLogService);

        _claimRepository = claimRepository;
        _auditLogService = auditLogService;
    }

    public async Task<ClaimDto?> GetByClaimNumberAsync(
        string claimNumber,
        string requestedBy,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(claimNumber))
        {
            throw new ArgumentException("Claim number cannot be null or whitespace.", nameof(claimNumber));
        }

        string normalizedClaimNumber = claimNumber.Trim().ToUpperInvariant();
        string effectiveOperator = string.IsNullOrWhiteSpace(requestedBy)
            ? DefaultOperator
            : requestedBy.Trim();

        Claim? claim = await _claimRepository.GetByClaimNumberAsync(normalizedClaimNumber, cancellationToken);

        if (claim is null)
        {
            CreateAuditLogRequestDto notFoundAudit = new CreateAuditLogRequestDto(
                null,
                ClaimNotFoundAuditAction,
                effectiveOperator,
                $"Claim '{normalizedClaimNumber}' was not found.");

            await _auditLogService.RecordAsync(notFoundAudit, cancellationToken);
            return null;
        }

        CreateAuditLogRequestDto foundAudit = new CreateAuditLogRequestDto(
            claim.Id,
            ClaimFoundAuditAction,
            effectiveOperator,
            $"Claim '{claim.ClaimNumber}' consulted with status '{claim.Status}'.");

        await _auditLogService.RecordAsync(foundAudit, cancellationToken);

        return MapToClaimDto(claim);
    }

    public async Task<IReadOnlyList<ClaimErrorSummaryDto>> GetRecentErrorsAsync(
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        if (maxResults < MinErrorResults || maxResults > MaxErrorResults)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxResults),
                maxResults,
                $"The maximum number of error records must be between {MinErrorResults} and {MaxErrorResults}.");
        }

        IReadOnlyList<Claim> errorClaims = await _claimRepository.GetRecentErrorsAsync(maxResults, cancellationToken);
        List<ClaimErrorSummaryDto> summaries = new List<ClaimErrorSummaryDto>(errorClaims.Count);

        foreach (Claim claim in errorClaims)
        {
            summaries.Add(MapToErrorSummaryDto(claim));
        }

        return summaries;
    }

    public async Task<IReadOnlyList<ClaimErrorSummaryDto>> GetRecentFailedClaimsAsync(
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        if (maxResults < MinErrorResults || maxResults > MaxErrorResults)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxResults),
                maxResults,
                $"The maximum number of failed claim records must be between {MinErrorResults} and {MaxErrorResults}.");
        }

        IReadOnlyList<Claim> failedClaims = await _claimRepository.GetRecentFailedClaimsAsync(maxResults, cancellationToken);
        List<ClaimErrorSummaryDto> summaries = new List<ClaimErrorSummaryDto>(failedClaims.Count);

        foreach (Claim claim in failedClaims)
        {
            summaries.Add(MapToErrorSummaryDto(claim));
        }

        return summaries;
    }

    private static ClaimDto MapToClaimDto(Claim claim)
    {
        string policyNumber = claim.Policy?.PolicyNumber ?? string.Empty;
        string customerName = claim.Policy?.CustomerName ?? string.Empty;
        string deviceModel = claim.Policy?.DeviceModel ?? string.Empty;
        string registeredImei = claim.Policy?.RegisteredImei ?? string.Empty;

        return new ClaimDto(
            claim.Id,
            claim.ClaimNumber,
            claim.PolicyId,
            policyNumber,
            customerName,
            deviceModel,
            registeredImei,
            claim.ReportedImei,
            claim.IncidentDescription,
            claim.Status.ToString(),
            claim.ErrorCode,
            claim.ErrorDetail,
            claim.CreatedAtUtc,
            claim.UpdatedAtUtc);
    }

    private static ClaimErrorSummaryDto MapToErrorSummaryDto(Claim claim)
    {
        string policyNumber = claim.Policy?.PolicyNumber ?? string.Empty;
        string customerName = claim.Policy?.CustomerName ?? string.Empty;
        string deviceModel = claim.Policy?.DeviceModel ?? string.Empty;
        string errorCode = claim.ErrorCode ?? "ERR_UNKNOWN";
        string errorDetail = claim.ErrorDetail ?? "Unspecified validation error.";

        return new ClaimErrorSummaryDto(
            claim.Id,
            claim.ClaimNumber,
            policyNumber,
            customerName,
            deviceModel,
            claim.ReportedImei,
            claim.Status.ToString(),
            errorCode,
            errorDetail,
            claim.CreatedAtUtc);
    }
}
