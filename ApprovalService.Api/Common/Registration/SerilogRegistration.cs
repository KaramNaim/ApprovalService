using AWS.Logger;
using AWS.Logger.SeriLog;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Json;

namespace ApprovalService.Api.Common.Registration;

public static class SerilogRegistration
{
    public static ILoggingBuilder RegisterSerilog(this ILoggingBuilder logging, IConfiguration configuration)
    {
        logging.ClearProviders();

        var logGroup = configuration["AWS:CloudWatch:LogGroup"] ?? "/approval-service";
        var region = configuration["AWS:Region"] ?? "eu-west-1";

        var awsLoggerConfig = new AWSLoggerConfig
        {
            LogGroup = logGroup,
            Region = region
        };

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("MassTransit", LogEventLevel.Information)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "ApprovalService")
            .WriteTo.Console()
            .WriteTo.AWSSeriLog(
                awsLoggerConfig,
                textFormatter: new JsonFormatter())
            .CreateLogger();

        logging.AddSerilog();

        return logging;
    }
}
