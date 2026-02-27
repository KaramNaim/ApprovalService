namespace ApprovalService.Contracts.Commands;

public record SubmitApprovalRequest
{
    public Guid ApprovalRequestId { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public string EntityId { get; init; } = string.Empty;
    public string RequestedBy { get; init; } = string.Empty;
    public string RequestedByRole { get; init; } = string.Empty;
    public string Mode { get; init; } = string.Empty;
    public int RequiredApprovals { get; init; }
    public int? MaxLevel { get; init; }
    public decimal? Amount { get; init; }
    public string? Currency { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
}
