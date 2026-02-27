using ApprovalService.Domain.Enums;

namespace ApprovalService.Domain.Models;

public class ApprovalDecision
{
    public Guid Id { get; set; }
    public Guid ApprovalRequestId { get; set; }
    public string DecidedByUserId { get; set; }
    public string DecidedByRole { get; set; }
    public DecisionType Decision { get; set; }
    public int Level { get; set; }
    public string Reason { get; set; }
    public string IpAddress { get; set; }
    public string SessionId { get; set; }
    public DateTime Timestamp { get; set; }

    // Navigation
    public ApprovalRequest ApprovalRequest { get; set; }
}
