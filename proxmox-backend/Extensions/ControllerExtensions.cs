using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.Validation;
using Sindika.AspNet.Validation.ActionFilter;
using Sindika.AspNet.Validation.Configuration;

namespace ProxmoxProvisioner.API.Extensions;

public static class ControllerExtensions
{
    public static IServiceCollection AddConfiguredControllers(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.Configure<ValidationSettings>(
            configuration.GetSection("ValidationSettings")
        );
        services.AddValidation();
        services.AddControllers(options =>
        {
            options.Filters.Add<ValidateModelStateFilter>();
        });
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressModelStateInvalidFilter = true;
        });

        return services;
    }
}
