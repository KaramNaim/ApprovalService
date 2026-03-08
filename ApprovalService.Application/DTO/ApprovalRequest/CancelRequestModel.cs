namespace ApprovalService.Application.DTO;

public class CancelRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string CancelledByUserId { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
    public string? SessionId { get; set; }
}
