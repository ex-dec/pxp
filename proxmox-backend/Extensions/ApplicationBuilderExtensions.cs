using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using ProxmoxProvisioner.API.API.Middlewares;
using ProxmoxProvisioner.API.Application.Seeders;
using ProxmoxProvisioner.API.Models;
using Sindika.AspNet.Validation.Middleware;

namespace ProxmoxProvisioner.API.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseConfiguredReverseProxy(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<ReverseProxySettings>>().Value;
        if (!settings.Enabled)
        {
            return app;
        }

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                               ForwardedHeaders.XForwardedProto |
                               ForwardedHeaders.XForwardedHost
        };

        // Trust the front proxy to provide scheme/host/client IP when TLS is terminated upstream.
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();

        app.UseForwardedHeaders(options);

        return app;
    }

    public static async Task<WebApplication> UseConfiguredDevelopmentToolsAsync(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger(options =>
            {
                options.RouteTemplate = "openapi/{documentName}.json";
            });
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "Proxmox Provisioner API");
            });

            using var scope = app.Services.CreateScope();
            await DbInitializer.Initialize(scope.ServiceProvider);
        }

        return app;
    }

    public static WebApplication UseConfiguredSecurityHeaders(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
            context.Response.Headers.Append("X-Frame-Options", "DENY");
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
            context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
            context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'");
            await next();
        });

        return app;
    }

    public static WebApplication UseConfiguredPipeline(this WebApplication app)
    {
        var reverseProxySettings = app.Services.GetRequiredService<IOptions<ReverseProxySettings>>().Value;
        if (!reverseProxySettings.Enabled)
        {
            app.UseHttpsRedirection();
        }

        app.UseCors("AllowFrontend");
        app.UseRateLimiter();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseMiddleware<InputValidationMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers().RequireRateLimiting("api");

        return app;
    }
}
