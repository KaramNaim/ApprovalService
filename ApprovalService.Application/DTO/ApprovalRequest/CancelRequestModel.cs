namespace ApprovalService.Application.DTO;

public class CancelRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string? Reason { get; set; }
}
