using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalPolicyConfiguration : IEntityTypeConfiguration<ApprovalPolicy>
{
    public void Configure(EntityTypeBuilder<ApprovalPolicy> builder)
    {
        builder.ToTable("ApprovalPolicy");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.EntityType).IsRequired();
        builder.Property(e => e.Mode).IsRequired();
        builder.Property(e => e.RequiredApprovals).IsRequired();

        builder.Property(e => e.MinAmount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.MaxAmount).HasColumnType("decimal(18,2)");

        // Policy lookup: entity type + active status + amount range
        builder.HasIndex(e => new { e.EntityType, e.IsActive })
            .HasDatabaseName("IX_ApprovalPolicy_EntityType_Active");
    }
}
