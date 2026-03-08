namespace ApprovalService.Application.DTO;

public class RejectRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string DecidedByUserId { get; set; } = string.Empty;
    public string DecidedByRole { get; set; } = string.Empty;
    public int Level { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? SessionId { get; set; }
    public List<string> UserRoles { get; set; } = new();
}
