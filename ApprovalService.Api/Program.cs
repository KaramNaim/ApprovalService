using ApprovalService.Api.Common.Middleware;
using ApprovalService.Api.Common.Registration;
using ApprovalService.Infrastructure.Context;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using PG.Authentication.Client.Extensions;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 1. Configuration sources
builder.Configuration.AddEnvironmentVariables();

// 2. Custom services (DB, MassTransit, Compression, OpenAPI)
builder.Services.RegisterServices(builder.Configuration);
builder.Services.RegisterMapper();
builder.Services.RegisterValidators();

// 3. Exception handling
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 5. Logging
builder.Logging.RegisterSerilog(builder.Configuration);
builder.Host.UseSerilog();

// 6. Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// 7. Health Checks
builder.Services.RegisterHealthChecks(builder.Configuration);

// 8. OpenTelemetry (distributed tracing → ADOT Collector → AWS X-Ray)
builder.Services.RegisterOpenTelemetry(builder.Configuration);

// 9. CORS - whitelisting origins from configuration
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        corsBuilder => corsBuilder.AllowAnyHeader()
                                  .AllowAnyMethod()
                                  .AllowCredentials()
                                  .WithOrigins(allowedOrigins));
});

var app = builder.Build();

// Seed development data
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var seedLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await SeedData.InitializeAsync(dbContext, seedLogger);
}

// Middleware pipeline
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();
app.UseExceptionHandler(_ => { });
app.UseSerilogRequestLogging();

// API docs
if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.UseOpenApi(options =>
    {
        options.Path = "/openapi/{documentName}.json";
    });

    app.MapScalarApiReference(opt =>
    {
        opt.Title = "ApprovalService Docs";
        opt.Theme = ScalarTheme.DeepSpace;
        opt.HideModels = true;
    });
}

app.UseCors("CorsPolicy");
app.UseHttpsRedirection();
app.UsePGAuth();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseResponseCompression();
app.MapControllers();

// Health probes: liveness (process alive) and readiness (dependencies healthy)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();
