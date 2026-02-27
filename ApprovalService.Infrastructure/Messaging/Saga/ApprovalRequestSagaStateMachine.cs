using MassTransit;
using ApprovalService.Contracts.Events;

namespace ApprovalService.Infrastructure.Messaging.Saga;

public class ApprovalRequestSagaStateMachine : MassTransitStateMachine<ApprovalRequestSagaState>
{
    public State Pending { get; private set; } = null!;
    public State Approved { get; private set; } = null!;
    public State Rejected { get; private set; } = null!;
    public State Expired { get; private set; } = null!;

    public Event<ApprovalRequested> ApprovalRequested { get; private set; } = null!;
    public Event<ApprovalApproved> ApprovalApproved { get; private set; } = null!;
    public Event<ApprovalRejected> ApprovalRejected { get; private set; } = null!;

    public ApprovalRequestSagaStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => ApprovalRequested, x => x.CorrelateById(ctx => ctx.Message.ApprovalRequestId));
        Event(() => ApprovalApproved, x => x.CorrelateById(ctx => ctx.Message.ApprovalRequestId));
        Event(() => ApprovalRejected, x => x.CorrelateById(ctx => ctx.Message.ApprovalRequestId));

        Initially(
            When(ApprovalRequested)
                .Then(ctx =>
                {
                    ctx.Saga.EntityType = ctx.Message.EntityType;
                    ctx.Saga.EntityId = ctx.Message.EntityId;
                    ctx.Saga.RequestedBy = ctx.Message.RequestedBy;
                    ctx.Saga.CorrelationIdValue = ctx.Message.CorrelationId;
                    ctx.Saga.CreatedAt = ctx.Message.Timestamp;
                })
                .TransitionTo(Pending));

        During(Pending,
            When(ApprovalApproved)
                .Then(ctx => ctx.Saga.CompletedAt = ctx.Message.Timestamp)
                .TransitionTo(Approved)
                .Finalize(),
            When(ApprovalRejected)
                .Then(ctx => ctx.Saga.CompletedAt = ctx.Message.Timestamp)
                .TransitionTo(Rejected)
                .Finalize());

        SetCompletedWhenFinalized();
    }
}
