namespace ApprovalService.Contracts.Events;

public record ApprovalEscalated
{
    public Guid ApprovalRequestId { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public string EntityId { get; init; } = string.Empty;
    public int EscalationLevel { get; init; }
    public double PendingHours { get; init; }
    public string RequestedByUserId { get; init; } = string.Empty;
    public decimal? Amount { get; init; }
    public string? Currency { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
    public List<string> EligibleApproverRoles { get; init; } = new();
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}
