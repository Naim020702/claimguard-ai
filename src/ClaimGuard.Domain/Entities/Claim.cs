using ClaimGuard.Domain.Enums;

namespace ClaimGuard.Domain.Entities;

public class Claim
{
    public Guid Id { get; set; }

    public string ClaimNumber { get; set; } = string.Empty;

    public Guid PolicyId { get; set; }

    public Policy? Policy { get; set; }

    public string ReportedImei { get; set; } = string.Empty;

    public string IncidentDescription { get; set; } = string.Empty;

    public ClaimStatus Status { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorDetail { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
