using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ApprovalService.Domain.Models;

namespace ApprovalService.Domain.Interfaces.Common;

public interface IAppDbContext
{
    #region DbSets
    DbSet<ApprovalRequest> ApprovalRequests { get; }
    DbSet<ApprovalDecision> ApprovalDecisions { get; }
    DbSet<ApprovalPolicy> ApprovalPolicies { get; }
    DbSet<ApprovalAuditLog> ApprovalAuditLogs { get; }
    DbSet<PolicyAuditLog> PolicyAuditLogs { get; }
    DbSet<ApprovalRoutingRule> ApprovalRoutingRules { get; }
    DbSet<IdempotencyRecord> IdempotencyRecords { get; }
    DbSet<ApprovalComment> ApprovalComments { get; }
    DbSet<ApprovalDelegation> ApprovalDelegations { get; }
    #endregion

    #region EF Core
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
    #endregion
}
