using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApprovalService.Domain.Models;

namespace ApprovalService.Infrastructure.Context.Configurations;

public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecord");

        builder.HasKey(e => e.Key);

        builder.Property(e => e.Key)
            .HasMaxLength(128);

        builder.Property(e => e.ResponseBody)
            .HasColumnType("nvarchar(max)");

        builder.HasIndex(e => e.ExpiresAt)
            .HasDatabaseName("IX_IdempotencyRecord_ExpiresAt");
    }
}
