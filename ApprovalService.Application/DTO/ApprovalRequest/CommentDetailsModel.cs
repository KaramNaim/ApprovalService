namespace ApprovalService.Application.DTO;

public class CommentDetailsModel
{
    public Guid Id { get; set; }
    public Guid ApprovalRequestId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
