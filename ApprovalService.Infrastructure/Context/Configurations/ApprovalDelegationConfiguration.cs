using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalDelegationConfiguration : IEntityTypeConfiguration<ApprovalDelegation>
{
    public void Configure(EntityTypeBuilder<ApprovalDelegation> builder)
    {
        builder.ToTable("ApprovalDelegation");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.FromUserId)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(e => e.ToUserId)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(e => e.Reason)
            .HasMaxLength(1000);

        builder.HasOne(e => e.Request)
            .WithMany(r => r.Delegations)
            .HasForeignKey(e => e.ApprovalRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.ApprovalRequestId)
            .HasDatabaseName("IX_ApprovalDelegation_RequestId");
    }
}
