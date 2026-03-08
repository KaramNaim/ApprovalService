using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Domain.Models;

public class ApprovalPolicy : BaseEntity
{
    public Guid Id { get; set; }
    public ApprovalEntityType EntityType { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int MaxLevel { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public int? EscalationThresholdHours { get; set; }

    // Navigation
    public ICollection<ApprovalRoutingRule> RoutingRules { get; set; } = new List<ApprovalRoutingRule>();
}
