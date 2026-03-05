using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class PendingApprovalModel
{
    public Guid Id { get; set; }
    public ApprovalEntityType EntityType { get; set; }
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int CurrentApprovalCount { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? CreatedOn { get; set; }
}
