using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class ApprovalCommentConfiguration : IEntityTypeConfiguration<ApprovalComment>
{
    public void Configure(EntityTypeBuilder<ApprovalComment> builder)
    {
        builder.ToTable("ApprovalComment");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(e => e.Message)
            .IsRequired()
            .HasMaxLength(2000);

        builder.HasOne(e => e.Request)
            .WithMany(r => r.Comments)
            .HasForeignKey(e => e.ApprovalRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ApprovalRequestId, e.CreatedAt })
            .HasDatabaseName("IX_ApprovalComment_RequestId_CreatedAt");
    }
}
