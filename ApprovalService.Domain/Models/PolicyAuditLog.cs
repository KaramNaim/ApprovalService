namespace ApprovalService.Domain.Models;

public class PolicyAuditLog
{
    public Guid Id { get; set; }
    public Guid PolicyId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; }
    public string PreviousValues { get; set; }
    public string NewValues { get; set; }
    public string IpAddress { get; set; }

    // Navigation
    public ApprovalPolicy Policy { get; set; } = null!;
}
