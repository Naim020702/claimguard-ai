namespace ClaimGuard.Domain.Entities;

public class Policy
{
    public Guid Id { get; set; }

    public string PolicyNumber { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string DeviceModel { get; set; } = string.Empty;

    public string RegisteredImei { get; set; } = string.Empty;

    public DateTime StartDateUtc { get; set; }

    public DateTime ExpirationDateUtc { get; set; }

    public bool IsActive { get; set; }

    public ICollection<Claim> Claims { get; set; } = new List<Claim>();

    public bool IsExpiredAt(DateTime evaluationDateUtc)
    {
        return !IsActive || evaluationDateUtc > ExpirationDateUtc;
    }
}
