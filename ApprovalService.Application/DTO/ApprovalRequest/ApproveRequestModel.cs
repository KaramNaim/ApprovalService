namespace ApprovalService.Application.DTO;

public class ApproveRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public int Level { get; set; }
    public string? Reason { get; set; }
}
