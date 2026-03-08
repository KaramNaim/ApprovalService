namespace ApprovalService.Domain.Models;

public class ApprovalDelegation
{
    public Guid Id { get; set; }
    public Guid ApprovalRequestId { get; set; }
    public string FromUserId { get; set; } = string.Empty;
    public string ToUserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime DelegatedAt { get; set; }

    public ApprovalRequest Request { get; set; } = null!;
}
