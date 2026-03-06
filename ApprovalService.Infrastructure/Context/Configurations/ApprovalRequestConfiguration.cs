using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> builder)
    {
        builder.ToTable("ApprovalRequest");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.EntityType).IsRequired();
        builder.Property(e => e.EntityId).IsRequired().HasMaxLength(256);
        builder.Property(e => e.RequestedByUserId).IsRequired().HasMaxLength(256);
        builder.Property(e => e.RequestedByRole).HasMaxLength(128);
        builder.Property(e => e.RequestedByIpAddress).HasMaxLength(64);
        builder.Property(e => e.RequestedBySessionId).HasMaxLength(256);
        builder.Property(e => e.Status).IsRequired();
        builder.Property(e => e.Mode).IsRequired();
        builder.Property(e => e.RequiredApprovals).IsRequired();
        builder.Property(e => e.Amount).HasColumnType("decimal(18,4)");
        builder.Property(e => e.Currency).HasMaxLength(3);
        builder.Property(e => e.CorrelationId).HasMaxLength(256);
        builder.Property(e => e.PolicyVersion).HasMaxLength(256);
        builder.Property(e => e.Metadata).HasColumnType("nvarchar(max)");
        builder.Property(e => e.RowVersion).IsRowVersion();

        // Idempotency: unique index on EntityType + EntityId for non-terminal requests
        builder.HasIndex(e => new { e.EntityType, e.EntityId })
            .HasDatabaseName("IX_ApprovalRequest_EntityType_EntityId");

        // Performance: composite index for GetPending and expiry queries (Status filter + CreatedOn ordering)
        builder.HasIndex(e => new { e.Status, e.CreatedOn })
            .HasDatabaseName("IX_ApprovalRequest_Status_CreatedOn");

        // Tracing: index on CorrelationId
        builder.HasIndex(e => e.CorrelationId)
            .HasDatabaseName("IX_ApprovalRequest_CorrelationId");

        // Navigation
        builder.HasMany(e => e.Decisions)
            .WithOne(d => d.ApprovalRequest)
            .HasForeignKey(d => d.ApprovalRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ignore computed property
        builder.Ignore(e => e.IsTerminal);
    }
}
