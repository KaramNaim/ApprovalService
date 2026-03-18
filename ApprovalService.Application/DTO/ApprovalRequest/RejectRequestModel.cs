namespace ApprovalService.Application.DTO;

public class RejectRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public int Level { get; set; }
    public string Reason { get; set; } = string.Empty;
}
