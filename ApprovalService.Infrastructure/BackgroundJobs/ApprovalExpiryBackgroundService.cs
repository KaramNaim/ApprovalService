using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ApprovalService.Application.Interfaces;
using ApprovalService.Application.Services;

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
                using var scope = _scopeFactory.CreateScope();
                var expiryService = scope.ServiceProvider.GetRequiredService<IApprovalExpiryService>();
                await expiryService.ProcessEscalationsAsync(stoppingToken);
                await expiryService.ProcessExpiredRequestsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error occurred while expiring stale approval requests");
            }

            await Task.Delay(TimeSpan.FromMinutes(_options.IntervalMinutes), stoppingToken);
        }
    }
}
