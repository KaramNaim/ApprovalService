namespace ApprovalService.Application.DTO;

public class BulkApproveRequestModel
{
    public List<Guid> ApprovalRequestIds { get; set; } = new();
    public string DecidedByUserId { get; set; } = string.Empty;
    public string DecidedByRole { get; set; } = string.Empty;
    public int Level { get; set; } = 1;
    public string Reason { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty;
    public List<string> UserRoles { get; set; } = new();
}
