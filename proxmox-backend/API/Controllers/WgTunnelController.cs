using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.RequestResponse;

namespace ProxmoxProvisioner.API.Controllers;

[ApiController]
[Route("api/wg-tunnel")]
[Authorize]
public class WgTunnelController : BaseController
{
    private readonly IWgTunnelService _wgTunnelService;
    private readonly ILogger<WgTunnelController> _logger;

    public WgTunnelController(
        IWgTunnelService wgTunnelService,
        ILogger<WgTunnelController> logger)
    {
        _wgTunnelService = wgTunnelService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyTunnels()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var tunnels = await _wgTunnelService.GetMyTunnelsAsync(userId);
        return Ok(ResponseHelper.Success(tunnels, "Get tunnels successfully"));
    }

    [HttpPost]
    public async Task<IActionResult> CreateTunnel([FromBody] CreateTunnelRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var tunnel = await _wgTunnelService.CreateTunnelAsync(request.Name, userId);
        return Ok(ResponseHelper.Success(tunnel, "Tunnel created successfully"));
    }

    [HttpPost("{localId}/enable")]
    public async Task<IActionResult> EnableTunnel(string localId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            await _wgTunnelService.EnableTunnelAsync(localId, userId);
            return Ok(ResponseHelper.Success<object>(null, "Tunnel enabled successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("{localId}/disable")]
    public async Task<IActionResult> DisableTunnel(string localId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            await _wgTunnelService.DisableTunnelAsync(localId, userId);
            return Ok(ResponseHelper.Success<object>(null, "Tunnel disabled successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpDelete("{localId}")]
    public async Task<IActionResult> DeleteTunnel(string localId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            await _wgTunnelService.DeleteTunnelAsync(localId, userId);
            return Ok(ResponseHelper.Success<object>(null, "Tunnel deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("{localId}/config")]
    public async Task<IActionResult> GetConfig(string localId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            var config = await _wgTunnelService.GetConfigAsync(localId, userId);
            return File(
                System.Text.Encoding.UTF8.GetBytes(config),
                "application/octet-stream",
                $"wg-config-{localId}.conf");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("{localId}/qrcode")]
    public async Task<IActionResult> GetQrCode(string localId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            var svg = await _wgTunnelService.GetQrCodeAsync(localId, userId);
            return Content(svg, "image/svg+xml");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}

public class CreateTunnelRequest
{
    public string Name { get; set; } = string.Empty;
}