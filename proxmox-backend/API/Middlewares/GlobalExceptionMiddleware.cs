using ProxmoxProvisioner.API.Common.Exceptions;
using ProxmoxProvisioner.API.Common.RequestResponse;

namespace ProxmoxProvisioner.API.API.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            if (ex.StatusCode >= 500)
            {
                _logger.LogError(ex, "Application exception: {Message}", ex.Message);
            }
            else
            {
                _logger.LogWarning(ex, "Application exception: {Message}", ex.Message);
            }

            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(
                ResponseHelper.Error<object>(null, ex.Code, ex.Message)
            );
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "Timeout: {Message}", ex.Message);
            context.Response.StatusCode = StatusCodes.Status408RequestTimeout;
            await context.Response.WriteAsJsonAsync(
                ResponseHelper.Error<object>(null, "ERR-006-TIMEOUT", ex.Message)
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(
                ResponseHelper.Error<object>(null, "ERR-999-UNHANDLED", "An unexpected error occurred.")
            );
        }
    }
}
