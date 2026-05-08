using Microsoft.EntityFrameworkCore;
using ProxmoxProvisioner.API.Infrastructure.DataContext;
using Sindika.AspNet.Connection.Postgresql;

namespace ProxmoxProvisioner.API.Extensions;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            var connectionManager = serviceProvider.GetRequiredService<PostgresqlConnectionManager>();
            options.UseNpgsql(connectionManager.GetConnectionString());
        });

        return services;
    }
}
