using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ApprovalService.Application.Interfaces;
using ApprovalService.Contracts.Events;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Models;
using ApprovalService.Infrastructure.Context;

namespace ApprovalService.Infrastructure.BackgroundJobs;

public class ApprovalExpiryBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ApprovalExpiryBackgroundService> _logger;
    private readonly ApprovalExpiryOptions _options;

    public ApprovalExpiryBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ApprovalExpiryBackgroundService> logger,
        IOptions<ApprovalExpiryOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "ApprovalExpiryBackgroundService started. Interval: {IntervalMinutes}m, Timeout: {TimeoutHours}h, BatchSize: {BatchSize}",
            _options.IntervalMinutes, _options.TimeoutHours, _options.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireStaleRequestsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error occurred while expiring stale approval requests");
            }

            await Task.Delay(TimeSpan.FromMinutes(_options.IntervalMinutes), stoppingToken);
        }
    }

    private async Task ExpireStaleRequestsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var eventPublisher = scope.ServiceProvider.GetRequiredService<IIntegrationEventPublisher>();

        var cutoff = DateTime.UtcNow.AddHours(-_options.TimeoutHours);

        var staleRequests = await context.ApprovalRequests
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

            // Audit log
            context.ApprovalAuditLogs.Add(new ApprovalAuditLog
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = request.Id,
                Action = "Expired",
                PerformedBy = "System",
                PerformedAt = DateTime.UtcNow,
                PreviousStatus = ApprovalStatus.Pending.ToString(),
                NewStatus = ApprovalStatus.Expired.ToString(),
                Details = $"Auto-expired after {_options.TimeoutHours} hours timeout",
                IpAddress = string.Empty,
                CorrelationId = request.CorrelationId
            });

            // Publish rejection event so downstream services know
            await eventPublisher.PublishAsync(new ApprovalRejected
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

        await context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Successfully expired {Count} approval requests", staleRequests.Count);
    }
}
