using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class CreateApprovalPolicyModel
{
    public ApprovalEntityType EntityType { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int MaxLevel { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public int? EscalationThresholdHours { get; set; }
    public List<RoutingRuleModel> RoutingRules { get; set; } = new();
}
