using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class ApprovalRequestDetailsModel
{
    public Guid Id { get; set; }
    public ApprovalEntityType EntityType { get; set; }
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string RequestedByRole { get; set; } = string.Empty;
    public ApprovalStatus Status { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int CurrentLevel { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public DateTime? CreatedOn { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<ApprovalDecisionModel> Decisions { get; set; } = new();
}
