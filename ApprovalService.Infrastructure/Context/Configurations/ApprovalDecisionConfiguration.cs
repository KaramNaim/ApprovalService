using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalDecisionConfiguration : IEntityTypeConfiguration<ApprovalDecision>
{
    public void Configure(EntityTypeBuilder<ApprovalDecision> builder)
    {
        builder.ToTable("ApprovalDecision");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.ApprovalRequestId).IsRequired();
        builder.Property(e => e.DecidedByUserId).IsRequired().HasMaxLength(256);
        builder.Property(e => e.DecidedByRole).HasMaxLength(128);
        builder.Property(e => e.Decision).IsRequired();
        builder.Property(e => e.Reason).HasMaxLength(1024);
        builder.Property(e => e.IpAddress).HasMaxLength(64);
        builder.Property(e => e.SessionId).HasMaxLength(256);
        builder.Property(e => e.Timestamp).IsRequired();

        // Defense in depth: same user cannot decide twice on the same request
        builder.HasIndex(e => new { e.ApprovalRequestId, e.DecidedByUserId })
            .IsUnique()
            .HasDatabaseName("IX_ApprovalDecision_RequestId_UserId");
    }
}
