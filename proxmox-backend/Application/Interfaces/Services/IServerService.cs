using ProxmoxProvisioner.API.Application.DTOs.Server;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Models;
using ProxmoxProvisioner.API.Models.Server;

namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IServerService
{
    Task<List<PveServer>> GetServersAsync(string userId, bool isAdmin);
    Task<PveServer?> GetServerAsync(Guid id, string userId, bool isAdmin);
    Task<PveServer> CreateServerAsync(ServerCreateParam param);
    Task<ServerActionResult> StartServerAsync(Guid id, string userId, bool isAdmin);
    Task<ServerActionResult> StopServerAsync(Guid id, string userId, bool isAdmin);
    Task<ServerActionResult> RestartServerAsync(Guid id, string userId, bool isAdmin);
    Task<ServerActionResult> DeleteServerAsync(Guid id, string userId, bool isAdmin);
    Task<VmStatus?> GetServerStatusAsync(Guid id, string userId, bool isAdmin);
    Task<PveServer?> UpdateServerAsync(Guid id, ServerUpdateParam param, bool isAdmin);
    Task<ServerActionResult> ResetVmPasswordAsync(Guid id, string userId, bool isAdmin, string username, string password);
    Task<NetworkInfoResponse> GetNetworkInfoAsync();
}
