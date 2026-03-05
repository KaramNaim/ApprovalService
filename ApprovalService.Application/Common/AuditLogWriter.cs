using ApprovalService.Domain.Interfaces.Common;
using ApprovalService.Domain.Models;

namespace ApprovalService.Application.Common;

public class AuditLogWriter : IAuditLogWriter
{
    private readonly IAppDbContext _context;

    public AuditLogWriter(IAppDbContext context)
    {
        _context = context;
    }

    public async Task WriteAsync(Guid approvalRequestId, string action, string performedBy,
        string? previousStatus, string newStatus, string? details = null,
        string? ipAddress = null, string? correlationId = null)
    {
        var auditLog = new ApprovalAuditLog
        {
            Id = Guid.NewGuid(),
            ApprovalRequestId = approvalRequestId,
            Action = action,
            PerformedBy = performedBy,
            PerformedAt = DateTime.UtcNow,
            PreviousStatus = previousStatus ?? string.Empty,
            NewStatus = newStatus,
            Details = details,
            IpAddress = ipAddress ?? string.Empty,
            CorrelationId = correlationId ?? string.Empty
        };

        await _context.ApprovalAuditLogs.AddAsync(auditLog);
    }
}
