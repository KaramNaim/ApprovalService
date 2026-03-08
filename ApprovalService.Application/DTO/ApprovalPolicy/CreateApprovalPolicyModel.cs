using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class CreateApprovalPolicyModel
{
    public ApprovalEntityType EntityType { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int MaxLevel { get; set; }
    public List<RoutingRuleModel> RoutingRules { get; set; } = new();
}
