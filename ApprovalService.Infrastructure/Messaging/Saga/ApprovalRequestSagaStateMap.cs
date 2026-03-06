using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApprovalService.Infrastructure.Messaging.Saga;

public class ApprovalRequestSagaStateMap : SagaClassMap<ApprovalRequestSagaState>
{
    protected override void Configure(EntityTypeBuilder<ApprovalRequestSagaState> entity, ModelBuilder model)
    {
        entity.ToTable("ApprovalRequestSaga");

        entity.Property(x => x.CurrentState).HasMaxLength(64);
        entity.Property(x => x.EntityType).HasMaxLength(128);
        entity.Property(x => x.EntityId).HasMaxLength(256);
        entity.Property(x => x.RequestedBy).HasMaxLength(256);
        entity.Property(x => x.CorrelationIdValue).HasMaxLength(256);
        entity.Property(x => x.CurrentApprovals);
        entity.Property(x => x.RequiredApprovals);
        entity.Property(x => x.RowVersion).IsRowVersion();

        entity.HasIndex(x => x.CurrentState)
            .HasDatabaseName("IX_ApprovalRequestSaga_CurrentState");
    }
}
