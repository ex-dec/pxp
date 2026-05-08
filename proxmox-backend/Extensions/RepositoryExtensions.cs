using ProxmoxProvisioner.API.Application.Interfaces.Repositories;
using ProxmoxProvisioner.API.Infrastructure.Repositories;

namespace ProxmoxProvisioner.API.Extensions;

public static class RepositoryExtensions
{
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IServerRepository, ServerRepository>();
        services.AddScoped<IDatabaseRecordRepository, DatabaseRecordRepository>();
        services.AddScoped<IWgClientRepository, WgClientRepository>();
        return services;
    }
}
