namespace ApprovalService.Contracts.Events;

public record ApprovalRequested
{
    public Guid ApprovalRequestId { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public string EntityId { get; init; } = string.Empty;
    public string RequestedBy { get; init; } = string.Empty;
    public decimal? Amount { get; init; }
    public string? Currency { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
    public List<string> EligibleApproverRoles { get; init; } = new();
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}
