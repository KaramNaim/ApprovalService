namespace ApprovalService.Application.DTO;

public class BulkRejectRequestModel
{
    public List<Guid> ApprovalRequestIds { get; set; } = new();
    public int Level { get; set; } = 1;
    public string Reason { get; set; } = string.Empty;
}
