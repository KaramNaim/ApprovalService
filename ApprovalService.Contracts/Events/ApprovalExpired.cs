namespace ApprovalService.Contracts.Events;

public record ApprovalExpired
{
    public Guid ApprovalRequestId { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public string EntityId { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}
