namespace ApprovalService.Application.DTO;

public class ApprovalRequestSSRModel
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? CreatedOn { get; set; }
    public DateTime? CompletedAt { get; set; }
}
