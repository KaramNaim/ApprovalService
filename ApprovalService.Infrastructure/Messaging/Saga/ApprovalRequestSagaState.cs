using MassTransit;

namespace ApprovalService.Infrastructure.Messaging.Saga;

public class ApprovalRequestSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public string CorrelationIdValue { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int CurrentApprovals { get; set; }
    public int RequiredApprovals { get; set; }
    public DateTime? CompletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
