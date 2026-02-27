namespace ApprovalService.Domain.Common;

public abstract class BaseEntity
{
    public DateTime? CreatedOn { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public Guid? ModifiedBy { get; set; }
    public bool? IsActive { get; set; }
}
