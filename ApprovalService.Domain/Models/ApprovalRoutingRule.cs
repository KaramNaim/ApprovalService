using ApprovalService.Domain.Common;

namespace ApprovalService.Domain.Models;

public class ApprovalRoutingRule : BaseEntity
{
    public Guid Id { get; set; }
    public Guid ApprovalPolicyId { get; set; }
    public int ApprovalLevel { get; set; }
    public string AllowedRole { get; set; } = string.Empty;

    // Navigation
    public ApprovalPolicy Policy { get; set; } = null!;
}
