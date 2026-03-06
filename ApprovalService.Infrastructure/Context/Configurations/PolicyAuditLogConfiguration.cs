using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class PolicyAuditLogConfiguration : IEntityTypeConfiguration<PolicyAuditLog>
{
    public void Configure(EntityTypeBuilder<PolicyAuditLog> builder)
    {
        builder.ToTable("PolicyAuditLog");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.PolicyId).IsRequired();
        builder.Property(e => e.Action).IsRequired().HasMaxLength(64);
        builder.Property(e => e.PerformedBy).IsRequired().HasMaxLength(256);
        builder.Property(e => e.PerformedAt).IsRequired();
        builder.Property(e => e.PreviousValues).HasColumnType("nvarchar(max)");
        builder.Property(e => e.NewValues).HasColumnType("nvarchar(max)");
        builder.Property(e => e.IpAddress).HasMaxLength(64);

        builder.HasIndex(e => e.PolicyId)
            .HasDatabaseName("IX_PolicyAuditLog_PolicyId");

        builder.HasOne(e => e.Policy)
            .WithMany()
            .HasForeignKey(e => e.PolicyId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
