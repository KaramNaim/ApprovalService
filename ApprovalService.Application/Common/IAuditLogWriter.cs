namespace ApprovalService.Application.Common;

public interface IAuditLogWriter
{
    Task WriteAsync(Guid approvalRequestId, string action, string performedBy,
        string? previousStatus, string newStatus, string? details = null,
        string? ipAddress = null, string? correlationId = null);
}
