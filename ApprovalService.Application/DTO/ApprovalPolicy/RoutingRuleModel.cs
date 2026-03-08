namespace ApprovalService.Application.DTO;

public class RoutingRuleModel
{
    public int ApprovalLevel { get; set; }
    public string AllowedRole { get; set; } = string.Empty;
}
