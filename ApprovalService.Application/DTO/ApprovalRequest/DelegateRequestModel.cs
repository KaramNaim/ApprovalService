namespace ApprovalService.Application.DTO;

public class DelegateRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string ToUserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
