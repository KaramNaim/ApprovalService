namespace ApprovalService.Domain.Enums;

public enum ApprovalStatus
{
    Submitted = 0,
    Pending = 1,
    PartiallyApproved = 2,
    Approved = 3,
    Rejected = 4,
    Expired = 5,
    Cancelled = 6
}
