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
    private readonly IRoutingRuleValidator _routingRuleValidator;
    private readonly ILogger<ApprovalExpiryService> _logger;
    private readonly ApprovalExpiryOptions _options;

    public ApprovalExpiryService(
        IAppDbContext context,
        IIntegrationEventPublisher eventPublisher,
        IAuditLogWriter auditLogWriter,
        IRoutingRuleValidator routingRuleValidator,
        ILogger<ApprovalExpiryService> logger,
        IOptions<ApprovalExpiryOptions> options)
    {
        _context = context;
        _eventPublisher = eventPublisher;
        _auditLogWriter = auditLogWriter;
        _routingRuleValidator = routingRuleValidator;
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

        var expiredCount = 0;

        foreach (var request in staleRequests)
        {
            try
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

                await _eventPublisher.PublishAsync(new ApprovalExpired
                {
                    ApprovalRequestId = request.Id,
                    EntityType = request.EntityType.ToString(),
                    EntityId = request.EntityId,
                    Reason = $"Auto-expired after {_options.TimeoutHours} hours timeout",
                    RequestedByUserId = request.RequestedByUserId,
                    Amount = request.Amount,
                    Currency = request.Currency,
                    Metadata = DeserializeMetadata(request.Metadata),
                    CorrelationId = request.CorrelationId,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);
                expiredCount++;

                _logger.LogInformation("Expired approval request {ApprovalRequestId} for {EntityType}/{EntityId}",
                    request.Id, request.EntityType, request.EntityId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error expiring request {ApprovalRequestId}", request.Id);
            }
        }

        _logger.LogInformation("Successfully expired {Count}/{Total} approval requests", expiredCount, staleRequests.Count);
    }

    public async Task ProcessEscalationsAsync(CancellationToken cancellationToken = default)
    {
        // Find pending/partially-approved requests that have an escalation policy
        var pendingRequests = await _context.ApprovalRequests
            .Where(r => r.Status == ApprovalStatus.Pending || r.Status == ApprovalStatus.PartiallyApproved)
            .OrderBy(r => r.CreatedOn)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);

        if (pendingRequests.Count == 0)
            return;

        // Load policies with escalation configured
        var entityTypes = pendingRequests.Select(r => r.EntityType).Distinct().ToList();
        var policies = await _context.ApprovalPolicies
            .AsNoTracking()
            .Where(p => entityTypes.Contains(p.EntityType)
                        && p.IsActive == true
                        && p.EscalationThresholdHours != null)
            .ToListAsync(cancellationToken);

        if (policies.Count == 0)
            return;

        var policyByEntityType = policies.ToDictionary(p => p.EntityType);
        var escalatedCount = 0;

        foreach (var request in pendingRequests)
        {
            if (!policyByEntityType.TryGetValue(request.EntityType, out var policy))
                continue;

            var pendingHours = (DateTime.UtcNow - (request.ModifiedOn ?? request.CreatedOn!.Value)).TotalHours;
            var thresholdHours = policy.EscalationThresholdHours!.Value * (request.EscalationCount + 1);

            if (pendingHours < thresholdHours)
                continue;

            try
            {
                request.EscalationCount++;
                request.ModifiedOn = DateTime.UtcNow;

                var nextLevel = request.Mode == ApprovalMode.Hierarchy ? request.CurrentLevel + 1 : 1;
                var eligibleRoles = await _routingRuleValidator.GetEligibleRolesAsync(request.EntityType, nextLevel);

                await _auditLogWriter.WriteAsync(
                    request.Id, "Escalated", "System",
                    request.Status.ToString(), request.Status.ToString(),
                    $"Escalated (level {request.EscalationCount}) after {pendingHours:F1} hours pending",
                    correlationId: request.CorrelationId);

                await _eventPublisher.PublishAsync(new ApprovalEscalated
                {
                    ApprovalRequestId = request.Id,
                    EntityType = request.EntityType.ToString(),
                    EntityId = request.EntityId,
                    EscalationLevel = request.EscalationCount,
                    PendingHours = Math.Round(pendingHours, 1),
                    RequestedByUserId = request.RequestedByUserId,
                    Amount = request.Amount,
                    Currency = request.Currency,
                    Metadata = DeserializeMetadata(request.Metadata),
                    EligibleApproverRoles = eligibleRoles,
                    CorrelationId = request.CorrelationId,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);
                escalatedCount++;

                _logger.LogInformation("Escalated approval request {ApprovalRequestId} (level {EscalationLevel}) after {PendingHours:F1}h",
                    request.Id, request.EscalationCount, pendingHours);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error escalating request {ApprovalRequestId}", request.Id);
            }
        }

        if (escalatedCount > 0)
            _logger.LogInformation("Escalated {Count} approval requests", escalatedCount);
    }

    private static Dictionary<string, string>? DeserializeMetadata(string? metadata)
    {
        if (string.IsNullOrEmpty(metadata))
            return null;

        try
        {
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(metadata);
        }
        catch
        {
            return null;
        }
    }
}
