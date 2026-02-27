using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalAuditLogConfiguration : IEntityTypeConfiguration<ApprovalAuditLog>
{
    public void Configure(EntityTypeBuilder<ApprovalAuditLog> builder)
    {
        builder.ToTable("ApprovalAuditLog");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.ApprovalRequestId).IsRequired();
        builder.Property(e => e.Action).IsRequired().HasMaxLength(64);
        builder.Property(e => e.PerformedBy).IsRequired().HasMaxLength(256);
        builder.Property(e => e.PerformedAt).IsRequired();
        builder.Property(e => e.PreviousStatus).HasMaxLength(64);
        builder.Property(e => e.NewStatus).HasMaxLength(64);
        builder.Property(e => e.Details).HasColumnType("nvarchar(max)");
        builder.Property(e => e.IpAddress).HasMaxLength(64);
        builder.Property(e => e.CorrelationId).HasMaxLength(256);

        // History queries
        builder.HasIndex(e => e.ApprovalRequestId)
            .HasDatabaseName("IX_ApprovalAuditLog_RequestId");

        // Navigation
        builder.HasOne(e => e.ApprovalRequest)
            .WithMany()
            .HasForeignKey(e => e.ApprovalRequestId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
