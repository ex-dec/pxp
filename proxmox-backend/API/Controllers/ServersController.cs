using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProxmoxProvisioner.API.Application.DTOs.Server;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.RequestResponse;
using ProxmoxProvisioner.API.Models.Server;
using ProxmoxProvisioner.API.API.Models.Server;
using Sindika.AspNet.Authentication.Attributes;

namespace ProxmoxProvisioner.API.Controllers;

[ApiController]
[Route("api/v1/server")]
[Authorize]
[Page("server", "Server Management")]
[PrivateScope]
public class ServersController : BaseController
{
    private readonly IServerService _serverService;

    public ServersController(
        IServerService serverService
    )
    {
        _serverService = serverService;
    }

    [Event("view")]
    [HttpGet]
    public async Task<IActionResult> GetServers()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var servers = await _serverService.GetServersAsync(userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(servers, "Get servers successfully"));
    }

    [Event("view")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetServer(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var server = await _serverService.GetServerAsync(id, userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(server, "Get server successfully"));
    }

    [Event("upsert")]
    [HttpPost]
    public async Task<IActionResult> CreateServer([FromBody] BaseRequest<CreateServerRequest> request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var server = await _serverService.CreateServerAsync(
            new ServerCreateParam
            {
                Name = request.Data.Name,
                Cores = request.Data.Cores,
                Ram = request.Data.Ram,
                Disk = request.Data.Disk,
                UserId = userId!,
                CiUser = request.Data.CiUser,
                CiPassword = request.Data.CiPassword,
                NetworkType = request.Data.NetworkType,
                IpAddress = request.Data.IpAddress,
                Gateway = request.Data.Gateway
            }
        );

        return CreatedAtAction(
            nameof(GetServer),
            new { id = server.Id },
            ResponseHelper.Success(server, "Create server successfully")
        );
    }

    [Event("upsert")]
    [HttpPost("{id}/start")]
    public async Task<IActionResult> StartServer(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _serverService.StartServerAsync(id, userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(result.Server, result.Message));
    }

    [Event("upsert")]
    [HttpPost("{id}/stop")]
    public async Task<IActionResult> StopServer(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _serverService.StopServerAsync(id, userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(result.Server, result.Message));
    }

    [Event("upsert")]
    [HttpPost("{id}/restart")]
    public async Task<IActionResult> RestartServer(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _serverService.RestartServerAsync(id, userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(result.Server, result.Message));
    }

    [Event("delete")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteServer(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _serverService.DeleteServerAsync(id, userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(result.Server, result.Message));
    }

    [Event("view")]
    [HttpGet("{id}/status")]
    public async Task<IActionResult> GetServerStatus(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var status = await _serverService.GetServerStatusAsync(id, userId!, User.IsInRole("Admin"));
        return Ok(ResponseHelper.Success(status, "Get server status successfully"));
    }

    [Event("upsert")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateServer(Guid id, [FromBody] BaseRequest<UpdateServerRequest> request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var server = await _serverService.UpdateServerAsync(
            id,
            new ServerUpdateParam
            {
                Cores = request.Data.Cores,
                Ram = request.Data.Ram,
                Disk = request.Data.Disk,
                UserId = userId!
            },
            User.IsInRole("Admin")
        );
        return Ok(ResponseHelper.Success(server, "Update server successfully"));
    }

    [Event("upsert")]
    [HttpPost("{id}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] BaseRequest<ResetPasswordRequest> request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _serverService.ResetVmPasswordAsync(
            id,
            userId!,
            User.IsInRole("Admin"),
            request.Data.Username,
            request.Data.NewPassword
        );
        return Ok(ResponseHelper.Success(result.Server, result.Message));
    }

    [Event("view")]
    [HttpGet("network-info")]
    public async Task<IActionResult> GetNetworkInfo()
    {
        var result = await _serverService.GetNetworkInfoAsync();
        return Ok(ResponseHelper.Success(result, "Network info retrieved successfully"));
    }
}
