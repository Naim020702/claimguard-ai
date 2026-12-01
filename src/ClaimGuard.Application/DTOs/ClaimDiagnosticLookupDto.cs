namespace ClaimGuard.Application.DTOs;

public sealed record ClaimDiagnosticLookupDto(
    bool Found,
    string RequestedClaimNumber,
    string DiagnosticMessage,
    ClaimDto? Claim);
