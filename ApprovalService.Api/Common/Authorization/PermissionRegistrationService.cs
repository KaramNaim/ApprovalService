using System.Net.Http.Json;

namespace ApprovalService.Api.Common.Authorization;

public class PermissionRegistrationService : BackgroundService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PermissionRegistrationService> _logger;

    public PermissionRegistrationService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<PermissionRegistrationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = _configuration.GetValue<bool>("PGAuthorization:Enabled");
        if (!enabled)
        {
            _logger.LogInformation("PGAuthorization is disabled — skipping permission registration");
            return;
        }

        var serviceUrl = _configuration["PGAuthorization:ServiceUrl"];
        var serviceName = _configuration["PGAuthorization:ServiceName"] ?? "approval-service";

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(serviceUrl!);
            client.Timeout = TimeSpan.FromSeconds(10);

            var payload = new
            {
                ServiceName = serviceName,
                Permissions = ApprovalPermissions.All.Select(p => new
                {
                    Name = p.Code,
                    p.DisplayName,
                    p.Description,
                    p.Category
                })
            };

            var response = await client.PostAsJsonAsync("api/permissions/register", payload, stoppingToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("Registered {Count} permissions with PG-Authorization", ApprovalPermissions.All.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to register permissions with PG-Authorization — permissions may already exist from a prior deployment");
        }
    }
}
