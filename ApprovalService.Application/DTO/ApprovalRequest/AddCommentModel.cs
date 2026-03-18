namespace ApprovalService.Application.DTO;

public class AddCommentModel
{
    public Guid ApprovalRequestId { get; set; }
    public string Message { get; set; } = string.Empty;
}
