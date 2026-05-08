using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Application.Services;

namespace ProxmoxProvisioner.API.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddHttpClient<IProxmoxService, ProxmoxService>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true
            });

        services.AddHttpClient<IWireGuardService, WireGuardService>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true
            });

        services.AddScoped<IProxmoxService, ProxmoxService>();
        services.AddScoped<IServerService, ServerService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPostgresConnectionService, PostgresConnectionService>();
        services.AddScoped<IDatabaseManagementService, DatabaseManagementService>();
        services.AddScoped<DatabaseBackupWorker>();
        services.AddScoped<IWireGuardService, WireGuardService>();
        services.AddScoped<IWgTunnelService, WgTunnelService>();

        return services;
    }
}
