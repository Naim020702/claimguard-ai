namespace ClaimGuard.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; }

    public Guid? ClaimId { get; set; }

    public Claim? Claim { get; set; }

    public string Action { get; set; } = string.Empty;

    public string PerformedBy { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public DateTime TimestampUtc { get; set; }
}
