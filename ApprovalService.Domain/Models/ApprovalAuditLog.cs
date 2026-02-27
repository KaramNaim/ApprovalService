namespace ApprovalService.Domain.Models;

public class ApprovalAuditLog
{
    public Guid Id { get; set; }
    public Guid ApprovalRequestId { get; set; }
    public string Action { get; set; }
    public string PerformedBy { get; set; }
    public DateTime PerformedAt { get; set; }
    public string PreviousStatus { get; set; }
    public string NewStatus { get; set; }
    public string Details { get; set; }
    public string IpAddress { get; set; }
    public string CorrelationId { get; set; }

    // Navigation
    public ApprovalRequest ApprovalRequest { get; set; }
}
