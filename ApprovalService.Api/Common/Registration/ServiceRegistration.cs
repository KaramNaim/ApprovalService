using Microsoft.AspNetCore.Authorization;
using System.Threading.RateLimiting;
using FluentValidation;
using MassTransit;
using SharpGrip.FluentValidation.AutoValidation.Mvc.Extensions;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using ApprovalService.Api.Common;
using ApprovalService.Application.Common;
using ApprovalService.Application.Interfaces;
using ApprovalService.Application.Services;
using ApprovalService.Domain.Interfaces.Common;
using ApprovalService.Infrastructure.BackgroundJobs;
using ApprovalService.Infrastructure.Context;
using ApprovalService.Infrastructure.Messaging.Consumers;
using ApprovalService.Infrastructure.Messaging.Publishers;
using ApprovalService.Infrastructure.Messaging.Saga;
using PG.Authentication.Client.Extensions;
using PG.Authorization.Client.Extensions;
using ApprovalService.Api.Common.Authorization;
using ApprovalService.Infrastructure.Messaging.Filters;
using PG.Authentication.Client.CurrentUser;
using IIntegrationEventPublisher = ApprovalService.Application.Interfaces.IIntegrationEventPublisher;
using System.Reflection;

namespace ApprovalService.Api.Common.Registration;

public static class ServiceRegistration
{
    public static IServiceCollection RegisterServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        // Application Services
        services.AddScoped<IAuditLogWriter, AuditLogWriter>();
        services.AddScoped<IPolicyAuditLogWriter, PolicyAuditLogWriter>();
        services.AddScoped<IApprovalService, ApprovalService.Application.Services.ApprovalService>();
        services.AddScoped<IApprovalPolicyService, ApprovalPolicyService>();
        services.AddScoped<IApprovalExpiryService, ApprovalExpiryService>();
        services.AddScoped<IRoutingRuleValidator, RoutingRuleValidator>();

        // Integration Event Publisher
        services.AddScoped<IIntegrationEventPublisher, IntegrationEventPublisher>();

        // User Context (populated per-request from ICurrentUser + HttpContext)
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext>(sp =>
        {
            var currentUser = sp.GetRequiredService<ICurrentUser>();
            var httpContext = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
            return new HttpUserContext
            {
                UserId = currentUser.UserId ?? string.Empty,
                PrimaryRole = currentUser.Roles.FirstOrDefault() ?? string.Empty,
                SessionId = currentUser.SessionId,
                IpAddress = httpContext?.Connection.RemoteIpAddress?.ToString(),
                Roles = currentUser.Roles.ToList()
            };
        });

        // MassTransit + RabbitMQ
        var rabbitHost = configuration["RabbitMq:Host"] ?? "localhost";
        var rabbitUser = configuration["RabbitMq:Username"] ?? "guest";
        var rabbitPass = configuration["RabbitMq:Password"] ?? "guest";

        services.AddMassTransit(x =>
        {
            x.AddConsumer<SubmitApprovalRequestConsumer>(typeof(SubmitApprovalRequestConsumerDefinition));

            x.AddSagaStateMachine<ApprovalRequestSagaStateMachine, ApprovalRequestSagaState>()
                .EntityFrameworkRepository(r =>
                {
                    r.ConcurrencyMode = ConcurrencyMode.Optimistic;
                    r.AddDbContext<DbContext, AppDbContext>((provider, builder) =>
                    {
                        builder.UseSqlServer(connectionString);
                    });
                    r.UseSqlServer();
                });

            x.SetKebabCaseEndpointNameFormatter();

            x.AddEntityFrameworkOutbox<AppDbContext>(o =>
            {
                o.UseSqlServer();
                o.UseBusOutbox();
                o.QueryDelay = TimeSpan.FromSeconds(1);
            });

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitHost, "/", h =>
                {
                    h.Username(rabbitUser);
                    h.Password(rabbitPass);
                });

                cfg.UseMessageRetry(r => r.Exponential(3,
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(15),
                    TimeSpan.FromSeconds(5)));

                cfg.UseConsumeFilter(typeof(CorrelationIdLogFilter<>), context);

                cfg.ConfigureEndpoints(context);
            });
        });

        // Authentication (PG.Authentication.Client - opaque token via gRPC + Redis cache)
        services.AddPGAuth(configuration);
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
            options.InstanceName = "approval-service:";
        });

        // Authorization (PG.Authorization.Client - permission-based access control)
        var authzEnabled = configuration.GetValue<bool>("PGAuthorization:Enabled");
        if (authzEnabled)
        {
            services.AddPGAuthorization(opts =>
            {
                opts.ServiceUrl = configuration["PGAuthorization:ServiceUrl"]!;
                opts.CacheTtlMinutes = configuration.GetValue<int>("PGAuthorization:CacheTtlMinutes");
                opts.ServiceName = configuration["PGAuthorization:ServiceName"];
            });
        }
        else
        {
            services.AddSingleton<IAuthorizationPolicyProvider, BypassPermissionPolicyProvider>();
        }

        services.AddHttpClient();
        services.AddHostedService<PermissionRegistrationService>();

        // OpenAPI
        services.AddOpenApiDocument(document =>
        {
            document.Title = "Approval Service APIs";
            document.Version = "v1";
            document.Description = "API documentation for ApprovalService - Maker-Checker approval workflows";
        });

        // Approval Expiry Background Service
        services.Configure<ApprovalExpiryOptions>(configuration.GetSection(ApprovalExpiryOptions.SectionName));
        services.AddHostedService<ApprovalExpiryBackgroundService>();

        // Rate Limiting
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddFixedWindowLimiter("write", limiter =>
            {
                limiter.PermitLimit = 10;
                limiter.Window = TimeSpan.FromSeconds(30);
                limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiter.QueueLimit = 0;
            });

            options.AddFixedWindowLimiter("read", limiter =>
            {
                limiter.PermitLimit = 60;
                limiter.Window = TimeSpan.FromSeconds(30);
                limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiter.QueueLimit = 0;
            });
        });

        // Response Compression
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });

        services.Configure<BrotliCompressionProviderOptions>(options =>
        {
            options.Level = System.IO.Compression.CompressionLevel.Optimal;
        });

        services.Configure<GzipCompressionProviderOptions>(options =>
        {
            options.Level = System.IO.Compression.CompressionLevel.Optimal;
        });

        return services;
    }

    public static IServiceCollection RegisterValidators(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.Load("ApprovalService.Application"));
        services.AddFluentValidationAutoValidation();
        return services;
    }
}
