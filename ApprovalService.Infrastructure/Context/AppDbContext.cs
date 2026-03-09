using MassTransit;
using Microsoft.EntityFrameworkCore;
using ApprovalService.Domain.Models;
using ApprovalService.Infrastructure.Messaging.Saga;

namespace ApprovalService.Infrastructure.Context;

public partial class AppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<ApprovalRequest> ApprovalRequests { get; set; }
    public DbSet<ApprovalDecision> ApprovalDecisions { get; set; }
    public DbSet<ApprovalPolicy> ApprovalPolicies { get; set; }
    public DbSet<ApprovalAuditLog> ApprovalAuditLogs { get; set; }
    public DbSet<PolicyAuditLog> PolicyAuditLogs { get; set; }
    public DbSet<ApprovalRoutingRule> ApprovalRoutingRules { get; set; }
    public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }
    public DbSet<ApprovalComment> ApprovalComments { get; set; }
    public DbSet<ApprovalDelegation> ApprovalDelegations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // MassTransit outbox + inbox
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();

        // MassTransit saga state
        new ApprovalRequestSagaStateMap().Configure(modelBuilder);

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
