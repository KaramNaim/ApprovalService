namespace ApprovalService.Api.Common.Authorization;

public static class ApprovalPermissions
{
    // Approval Request permissions
    public const string RequestList = "approval.request.list";
    public const string RequestRead = "approval.request.read";
    public const string RequestListPending = "approval.request.list-pending";
    public const string RequestReadHistory = "approval.request.read-history";
    public const string RequestApprove = "approval.request.approve";
    public const string RequestReject = "approval.request.reject";
    public const string RequestCancel = "approval.request.cancel";
    public const string RequestEscalate = "approval.request.escalate";
    public const string RequestReassign = "approval.request.reassign";
    public const string RequestDelegate = "approval.request.delegate";
    public const string RequestComment = "approval.request.comment";
    public const string RequestReadComments = "approval.request.read-comments";
    public const string RequestBulkApprove = "approval.request.bulk-approve";
    public const string RequestBulkReject = "approval.request.bulk-reject";

    // Approval Policy permissions
    public const string PolicyList = "approval.policy.list";
    public const string PolicyRead = "approval.policy.read";
    public const string PolicyReadRules = "approval.policy.read-rules";
    public const string PolicyCreate = "approval.policy.create";
    public const string PolicyUpdate = "approval.policy.update";
    public const string PolicyManage = "approval.policy.manage";

    public static IReadOnlyList<PermissionDefinition> All =>
    [
        new(RequestList, "List Approval Requests", "View list of approval requests", "approval.request"),
        new(RequestRead, "Read Approval Request", "View a specific approval request", "approval.request"),
        new(RequestListPending, "List Pending Approvals", "View pending approval requests", "approval.request"),
        new(RequestReadHistory, "Read Approval History", "View approval decision history", "approval.request"),
        new(RequestApprove, "Approve Request", "Approve an approval request", "approval.request"),
        new(RequestReject, "Reject Request", "Reject an approval request", "approval.request"),
        new(RequestCancel, "Cancel Request", "Cancel an approval request", "approval.request"),
        new(RequestEscalate, "Escalate Request", "Escalate an approval request", "approval.request"),
        new(RequestReassign, "Reassign Request", "Reassign an approval request to another approver", "approval.request"),
        new(RequestDelegate, "Delegate Request", "Delegate approval authority to another user", "approval.request"),
        new(RequestComment, "Add Comment", "Add a comment to an approval request", "approval.request"),
        new(RequestReadComments, "Read Comments", "View comments on an approval request", "approval.request"),
        new(RequestBulkApprove, "Bulk Approve", "Approve multiple requests at once", "approval.request"),
        new(RequestBulkReject, "Bulk Reject", "Reject multiple requests at once", "approval.request"),
        new(PolicyList, "List Policies", "View all approval policies", "approval.policy"),
        new(PolicyRead, "Read Policy", "View a specific approval policy", "approval.policy"),
        new(PolicyReadRules, "Read Routing Rules", "View policy routing rules", "approval.policy"),
        new(PolicyCreate, "Create Policy", "Create a new approval policy", "approval.policy"),
        new(PolicyUpdate, "Update Policy", "Update an existing approval policy", "approval.policy"),
        new(PolicyManage, "Manage Policy", "Activate or deactivate approval policies", "approval.policy"),
    ];
}

public record PermissionDefinition(string Code, string DisplayName, string Description, string Category);
