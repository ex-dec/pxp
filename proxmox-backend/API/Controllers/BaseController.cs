using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace ProxmoxProvisioner.API.Controllers;

[Controller]
public abstract class BaseController : ControllerBase
{
    protected string Username =>
        User.FindFirst("preferred_username")?.Value
        ?? User.FindFirst(ClaimTypes.Name)?.Value
        ?? string.Empty;

    protected string UserId =>
        User.FindFirst("user_id")?.Value
        ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? string.Empty;

    protected string Name =>
        User.FindFirst("name")?.Value
        ?? User.FindFirst(ClaimTypes.Name)?.Value
        ?? string.Empty;

    protected string Email =>
        User.FindFirst("email")?.Value
        ?? User.FindFirst(ClaimTypes.Email)?.Value
        ?? string.Empty;

    protected string AccessToken =>
        Request.Headers.Authorization.ToString().Replace("Bearer ", string.Empty);

    protected string RoleCodeActive =>
        Request.Headers["X-Role-Active"].ToString();

    protected string ApplicationId =>
        Request.Headers["X-Application-Active"].ToString();
}
