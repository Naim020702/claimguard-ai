namespace ClaimGuard.Domain.Constants;

public static class ClaimErrorCodes
{
    public const string ImeiMismatch = "ERR_IMEI_MISMATCH";
    public const string PolicyExpired = "ERR_POLICY_EXPIRED";
    public const string DuplicateClaim = "ERR_DUPLICATE_CLAIM";
    public const string CoverageExcluded = "ERR_COVERAGE_EXCLUDED";
}
