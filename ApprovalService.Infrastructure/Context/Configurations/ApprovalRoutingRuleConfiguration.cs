using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalRoutingRuleConfiguration : IEntityTypeConfiguration<ApprovalRoutingRule>
{
    public void Configure(EntityTypeBuilder<ApprovalRoutingRule> builder)
    {
        builder.ToTable("ApprovalRoutingRule");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.AllowedRole).IsRequired().HasMaxLength(128);
        builder.Property(e => e.ApprovalLevel).IsRequired();

        builder.HasOne(e => e.Policy)
            .WithMany(p => p.RoutingRules)
            .HasForeignKey(e => e.ApprovalPolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        // Prevent duplicate: same policy + level + role
        builder.HasIndex(e => new { e.ApprovalPolicyId, e.ApprovalLevel, e.AllowedRole })
            .IsUnique()
            .HasDatabaseName("IX_ApprovalRoutingRule_Policy_Level_Role");

        // Query perf: lookup by policy
        builder.HasIndex(e => e.ApprovalPolicyId)
            .HasDatabaseName("IX_ApprovalRoutingRule_PolicyId");
    }
}
