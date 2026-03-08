using Mapster;
using MapsterMapper;
using ApprovalService.Application.Mapper;

namespace ApprovalService.Api.Common.Registration;

public static class MapperRegistration
{
    public static IServiceCollection RegisterMapper(this IServiceCollection services)
    {
        var config = TypeAdapterConfig.GlobalSettings;
        config.Scan(typeof(MapsterConfig).Assembly);

        services.AddSingleton(config);
        services.AddScoped<IMapper, ServiceMapper>();

        return services;
    }
}
