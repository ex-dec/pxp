using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace ProxmoxProvisioner.API.Extensions;

public static class RateLimiterExtensions
{
    public static IServiceCollection AddConfiguredRateLimiter(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("auth", config =>
            {
                config.PermitLimit = 5;
                config.Window = TimeSpan.FromMinutes(1);
                config.QueueLimit = 0;
            });

            options.AddFixedWindowLimiter("api", config =>
            {
                config.PermitLimit = 100;
                config.Window = TimeSpan.FromMinutes(1);
                config.QueueLimit = 10;
            });

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = 429;
                await context.HttpContext.Response.WriteAsync(
                    "Too many requests. Please try again later.",
                    token
                );
            };
        });

        return services;
    }
}
