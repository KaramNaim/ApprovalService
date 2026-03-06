using ApprovalService.Domain.Models;

namespace ApprovalService.Application.Common;

public interface IPolicyAuditLogWriter
{
    Task WriteAsync(Guid policyId, string action, string performedBy,
        ApprovalPolicy? previousState, ApprovalPolicy? newState, string? ipAddress = null);
}
