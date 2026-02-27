using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class CreateApprovalPolicyModel
{
    public ApprovalEntityType EntityType { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int MaxLevel { get; set; }
}

public class UpdateApprovalPolicyModel
{
    public Guid Id { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int MaxLevel { get; set; }
}

public class ApprovalPolicyDetailsModel
{
    public Guid Id { get; set; }
    public ApprovalEntityType EntityType { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int MaxLevel { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedOn { get; set; }
}
