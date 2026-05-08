using Microsoft.AspNetCore.Mvc;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.RequestResponse;
using ProxmoxProvisioner.API.Models.Auth;
using Sindika.AspNet.Authentication.Attributes;

namespace ProxmoxProvisioner.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
[PublicScope]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] BaseRequest<LoginRequest> request)
    {
        var result = await _authService.LoginAsync(request.Data);
        return Ok(ResponseHelper.Success(result, "Login successfully"));
    }
}
