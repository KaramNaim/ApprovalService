using ApprovalService.Domain.Interfaces.Common;
using ApprovalService.Domain.Models;
using Newtonsoft.Json;

namespace ApprovalService.Application.Common;

public class PolicyAuditLogWriter : IPolicyAuditLogWriter
{
    private readonly IAppDbContext _context;

    public PolicyAuditLogWriter(IAppDbContext context)
    {
        _context = context;
    }

    public async Task WriteAsync(Guid policyId, string action, string performedBy,
        ApprovalPolicy? previousState, ApprovalPolicy? newState, string? ipAddress = null)
    {
        var auditLog = new PolicyAuditLog
        {
            Id = Guid.NewGuid(),
            PolicyId = policyId,
            Action = action,
            PerformedBy = performedBy,
            PerformedAt = DateTime.UtcNow,
            PreviousValues = previousState != null ? SerializePolicy(previousState) : string.Empty,
            NewValues = newState != null ? SerializePolicy(newState) : string.Empty,
            IpAddress = ipAddress ?? string.Empty
        };

        await _context.PolicyAuditLogs.AddAsync(auditLog);
    }

    private static string SerializePolicy(ApprovalPolicy policy) =>
        JsonConvert.SerializeObject(new
        {
            policy.EntityType,
            policy.Mode,
            policy.RequiredApprovals,
            policy.MaxLevel,
            policy.IsActive,
            RoutingRules = policy.RoutingRules.Select(r => new
            {
                r.ApprovalLevel,
                r.AllowedRole
            })
        });
}
