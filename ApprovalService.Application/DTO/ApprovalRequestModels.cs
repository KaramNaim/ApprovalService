using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class CreateApprovalRequestModel
{
    public ApprovalEntityType EntityType { get; set; }
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string RequestedByRole { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? SessionId { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public Dictionary<string, string>? Metadata { get; set; }
}

public class ApproveRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string DecidedByUserId { get; set; } = string.Empty;
    public string DecidedByRole { get; set; } = string.Empty;
    public int Level { get; set; }
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
    public string? SessionId { get; set; }
}

public class RejectRequestModel
{
    public Guid ApprovalRequestId { get; set; }
    public string DecidedByUserId { get; set; } = string.Empty;
    public string DecidedByRole { get; set; } = string.Empty;
    public int Level { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? SessionId { get; set; }
}

public class ApprovalRequestDetailsModel
{
    public Guid Id { get; set; }
    public ApprovalEntityType EntityType { get; set; }
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string RequestedByRole { get; set; } = string.Empty;
    public ApprovalStatus Status { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int CurrentLevel { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public DateTime? CreatedOn { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<ApprovalDecisionModel> Decisions { get; set; } = new();
}

public class ApprovalDecisionModel
{
    public Guid Id { get; set; }
    public string DecidedByUserId { get; set; } = string.Empty;
    public string DecidedByRole { get; set; } = string.Empty;
    public DecisionType Decision { get; set; }
    public int Level { get; set; }
    public string? Reason { get; set; }
    public DateTime Timestamp { get; set; }
}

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

public class ApprovalHistoryModel
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; }
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class ApprovalRequestSSRModel
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? CreatedOn { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ApprovalRequestFilter
{
    public string? QuickSearch { get; set; }
    public ApprovalEntityType? EntityType { get; set; }
    public ApprovalStatus? Status { get; set; }
}
