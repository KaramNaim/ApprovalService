using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ApprovalService.Application.Common;
using ApprovalService.Application.Interfaces;
using ApprovalService.Contracts.Events;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Interfaces.Common;

namespace ApprovalService.Application.Services;

public class ApprovalExpiryService : IApprovalExpiryService
{
    private readonly IAppDbContext _context;
    private readonly IIntegrationEventPublisher _eventPublisher;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly ILogger<ApprovalExpiryService> _logger;
    private readonly ApprovalExpiryOptions _options;

    public ApprovalExpiryService(
        IAppDbContext context,
        IIntegrationEventPublisher eventPublisher,
        IAuditLogWriter auditLogWriter,
        ILogger<ApprovalExpiryService> logger,
        IOptions<ApprovalExpiryOptions> options)
    {
        _context = context;
        _eventPublisher = eventPublisher;
        _auditLogWriter = auditLogWriter;
        _logger = logger;
        _options = options.Value;
    }

    public async Task ProcessExpiredRequestsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddHours(-_options.TimeoutHours);

        var staleRequests = await _context.ApprovalRequests
            .Where(r => (r.Status == ApprovalStatus.Pending || r.Status == ApprovalStatus.PartiallyApproved)
                        && r.CreatedOn <= cutoff)
            .OrderBy(r => r.CreatedOn)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);

        if (staleRequests.Count == 0)
            return;

        _logger.LogInformation("Found {Count} stale approval requests to expire", staleRequests.Count);

        foreach (var request in staleRequests)
        {
            var result = request.Expire();
            if (result != Error.None)
            {
                _logger.LogWarning("Failed to expire request {ApprovalRequestId}: {Error}", request.Id, result);
                continue;
            }

            await _auditLogWriter.WriteAsync(
                request.Id, "Expired", "System",
                ApprovalStatus.Pending.ToString(), ApprovalStatus.Expired.ToString(),
                $"Auto-expired after {_options.TimeoutHours} hours timeout",
                correlationId: request.CorrelationId);

            await _eventPublisher.PublishAsync(new ApprovalRejected
            {
                ApprovalRequestId = request.Id,
                EntityType = request.EntityType.ToString(),
                EntityId = request.EntityId,
                RejectedBy = "System",
                Reason = $"Auto-expired after {_options.TimeoutHours} hours timeout",
                CorrelationId = request.CorrelationId,
                Timestamp = DateTime.UtcNow
            }, cancellationToken);

            _logger.LogInformation("Expired approval request {ApprovalRequestId} for {EntityType}/{EntityId}",
                request.Id, request.EntityType, request.EntityId);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Successfully expired {Count} approval requests", staleRequests.Count);
    }
}
