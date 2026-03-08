namespace ApprovalService.Application.DTO;

public class ReassignRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string ReassignedByUserId { get; set; } = string.Empty;
    public string NewApproverUserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
