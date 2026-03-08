namespace ApprovalService.Application.DTO;

public class AddCommentModel
{
    public Guid ApprovalRequestId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
