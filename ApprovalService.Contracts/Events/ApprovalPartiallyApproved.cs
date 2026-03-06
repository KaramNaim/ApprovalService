namespace ApprovalService.Contracts.Events;

public record ApprovalPartiallyApproved
{
    public Guid ApprovalRequestId { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public string EntityId { get; init; } = string.Empty;
    public string ApprovedBy { get; init; } = string.Empty;
    public int CurrentApprovals { get; init; }
    public int RequiredApprovals { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}
