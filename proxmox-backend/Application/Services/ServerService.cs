using Microsoft.Extensions.Options;
using ProxmoxProvisioner.API.Application.DTOs.Server;
using ProxmoxProvisioner.API.Application.Interfaces.Repositories;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.Exceptions;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Models;
using ProxmoxProvisioner.API.Models.Server;

namespace ProxmoxProvisioner.API.Application.Services;

public class ServerService : IServerService
{
    private readonly IServerRepository _serverRepository;
    private readonly IProxmoxService _proxmoxService;
    private readonly ILogger<ServerService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ProxmoxSettings _settings;

    public ServerService(
        IServerRepository serverRepository,
        IProxmoxService proxmoxService,
        ILogger<ServerService> logger,
        IServiceScopeFactory scopeFactory,
        IOptions<ProxmoxSettings> options
    )
    {
        _serverRepository = serverRepository;
        _proxmoxService = proxmoxService;
        _logger = logger;
        _scopeFactory = scopeFactory;
        _settings = options.Value;
    }

    public Task<List<PveServer>> GetServersAsync(string userId, bool isAdmin)
    {
        return isAdmin
            ? _serverRepository.GetActiveAsync()
            : _serverRepository.GetActiveByOwnerAsync(userId);
    }

    public async Task<PveServer?> GetServerAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await _serverRepository.GetActiveByIdAsync(id);
        if (server == null)
        {
            throw new NotFoundAppException("Server not found");
        }

        if (!CanAccess(server, userId, isAdmin))
        {
            throw new ForbiddenAppException("You do not have access to this server");
        }

        return server;
    }

    public async Task<PveServer> CreateServerAsync(ServerCreateParam param)
    {
        _logger.LogInformation("User {UserId} creating server {Name}", param.UserId, param.Name);

        var vmid = await _proxmoxService.CloneTemplateAsync(
            param.Name,
            param.Cores,
            param.Ram,
            param.Disk,
            new CloudInitOptions
            {
                CiUser = param.CiUser,
                CiPassword = param.CiPassword,
                NetworkType = param.NetworkType,
                IpAddress = param.IpAddress,
                Gateway = param.Gateway
            }
        );

        var server = new PveServer
        {
            Name = param.Name,
            OwnerId = param.UserId,
            ProxmoxVmid = vmid,
            Status = "Running",
            CpuCores = param.Cores,
            Ram = param.Ram,
            DiskSize = param.Disk,
            CreatedBy = param.UserId,
            IpAddress = param.NetworkType?.ToLower() == "static" ? param.IpAddress?.Split('/')[0] : null
        };

        await _serverRepository.CreateAsync(server);
        StartIpAddressSync(server.Id, vmid);
        return server;
    }

    public async Task<ServerActionResult> StartServerAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await RequireOwnedServerAsync(id, userId, isAdmin);
        if (server == null)
        {
            return new ServerActionResult();
        }

        var success = await _proxmoxService.StartVmAsync(server.ProxmoxVmid);
        if (success)
        {
            server.Status = "Running";
            server.UpdatedBy = userId;
            server.UpdatedDate = DateTimeOffset.UtcNow;
            await _serverRepository.UpdateAsync(server);
            return new ServerActionResult { Message = "Server started successfully", Server = server };
        }

        throw new BadRequestAppException("Failed to start server");
    }

    public async Task<ServerActionResult> StopServerAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await RequireOwnedServerAsync(id, userId, isAdmin);
        if (server == null)
        {
            return new ServerActionResult();
        }

        var success = await _proxmoxService.StopVmAsync(server.ProxmoxVmid);
        if (success)
        {
            server.Status = "Stopped";
            server.UpdatedBy = userId;
            server.UpdatedDate = DateTimeOffset.UtcNow;
            await _serverRepository.UpdateAsync(server);
            return new ServerActionResult { Message = "Server stopped successfully", Server = server };
        }

        throw new BadRequestAppException("Failed to stop server");
    }

    public async Task<ServerActionResult> RestartServerAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await RequireOwnedServerAsync(id, userId, isAdmin);
        if (server == null)
        {
            return new ServerActionResult();
        }

        await _proxmoxService.StopVmAsync(server.ProxmoxVmid);
        await Task.Delay(2000);
        await _proxmoxService.StartVmAsync(server.ProxmoxVmid);

        server.Status = "Running";
        server.UpdatedBy = userId;
        server.UpdatedDate = DateTimeOffset.UtcNow;
        await _serverRepository.UpdateAsync(server);

        return new ServerActionResult { Message = "Server restarted successfully", Server = server };
    }

    public async Task<ServerActionResult> DeleteServerAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await RequireOwnedServerAsync(id, userId, isAdmin);
        if (server == null)
        {
            return new ServerActionResult();
        }

        await _proxmoxService.DeleteVmAsync(server.ProxmoxVmid);

        server.IsActive = false;
        server.DeletedBy = userId;
        server.DeletedDate = DateTimeOffset.UtcNow;
        server.UpdatedBy = userId;
        server.UpdatedDate = DateTimeOffset.UtcNow;
        await _serverRepository.UpdateAsync(server);

        return new ServerActionResult { Message = "Server deleted successfully", Server = server };
    }

    public async Task<VmStatus?> GetServerStatusAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await RequireOwnedServerAsync(id, userId, isAdmin);
        return await _proxmoxService.GetVmStatusAsync(server.ProxmoxVmid);
    }

    public async Task<PveServer?> UpdateServerAsync(Guid id, ServerUpdateParam param, bool isAdmin)
    {
        var server = await RequireOwnedServerAsync(id, param.UserId, isAdmin);
        if (server == null)
        {
            return null;
        }

        await _proxmoxService.ResizeVmAsync(server.ProxmoxVmid, param.Cores, param.Ram, param.Disk);

        if (param.Cores.HasValue) server.CpuCores = param.Cores.Value;
        if (param.Ram.HasValue) server.Ram = param.Ram.Value;
        if (param.Disk.HasValue) server.DiskSize += param.Disk.Value;
        server.UpdatedBy = param.UserId;
        server.UpdatedDate = DateTimeOffset.UtcNow;

        await _serverRepository.UpdateAsync(server);
        return server;
    }

    public async Task<ServerActionResult> ResetVmPasswordAsync(Guid id, string userId, bool isAdmin, string username, string password)
    {
        var server = await RequireOwnedServerAsync(id, userId, isAdmin);

        var success = await _proxmoxService.SetVmPasswordAsync(server.ProxmoxVmid, username, password);
        if (!success)
        {
            throw new BadRequestAppException("Failed to reset password. Make sure the VM is running and QEMU Guest Agent is active.");
        }

        return new ServerActionResult { Message = "Password reset successfully", Server = server };
    }

    public async Task<NetworkInfoResponse> GetNetworkInfoAsync()
    {
        var response = new NetworkInfoResponse
        {
            Gateway = _settings.NetworkGateway,
            SubnetSuffix = _settings.NetworkSubnetSuffix
        };

        if (string.IsNullOrEmpty(_settings.NetworkIpRangeStart) || string.IsNullOrEmpty(_settings.NetworkIpRangeEnd))
        {
            return response; // No range configured
        }

        try
        {
            var startIpParts = _settings.NetworkIpRangeStart.Split('.').Select(int.Parse).ToArray();
            var endIpParts = _settings.NetworkIpRangeEnd.Split('.').Select(int.Parse).ToArray();
            
            // Assume /24 network for simplicity of iteration (only last octet changes)
            var prefix = $"{startIpParts[0]}.{startIpParts[1]}.{startIpParts[2]}";
            int start = startIpParts[3];
            int end = endIpParts[3];

            var allIps = new List<string>();
            for (int i = start; i <= end; i++)
            {
                allIps.Add($"{prefix}.{i}");
            }

            var usedIps = await _proxmoxService.GetUsedIpAddressesAsync();
            response.UsedIps = usedIps;
            response.AvailableIps = allIps.Where(ip => !usedIps.Contains(ip)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to generate available IPs: {Error}", ex.Message);
        }

        return response;
    }

    private async Task<PveServer> RequireOwnedServerAsync(Guid id, string userId, bool isAdmin)
    {
        var server = await _serverRepository.GetActiveByIdAsync(id);
        if (server == null)
        {
            throw new NotFoundAppException("Server not found");
        }

        if (!CanAccess(server, userId, isAdmin))
        {
            throw new ForbiddenAppException("You do not have access to this server");
        }

        return server;
    }

    private static bool CanAccess(PveServer? server, string userId, bool isAdmin)
    {
        return server != null && (isAdmin || server.OwnerId == userId);
    }

    private void StartIpAddressSync(Guid serverId, int vmid)
    {
        _ = Task.Run(async () =>
        {
            using var scope = _scopeFactory.CreateScope();
            var scopedProxmoxService = scope.ServiceProvider.GetRequiredService<IProxmoxService>();
            var scopedRepository = scope.ServiceProvider.GetRequiredService<IServerRepository>();
            
            // Coba ambil IP hingga 30 kali (total 5 menit)
            for (int i = 0; i < 30; i++)
            {
                await Task.Delay(10000); // Tunggu 10 detik setiap iterasi
                try
                {
                    var ip = await scopedProxmoxService.GetVmIpAddressAsync(vmid);
                    if (!string.IsNullOrEmpty(ip))
                    {
                        var dbServer = await scopedRepository.GetActiveByIdAsync(serverId);
                        if (dbServer != null && dbServer.IpAddress != ip)
                        {
                            dbServer.IpAddress = ip;
                            dbServer.UpdatedDate = DateTimeOffset.UtcNow;
                            await scopedRepository.UpdateAsync(dbServer);
                        }
                        // IP berhasil didapat dan disimpan, keluar dari loop
                        break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Attempt {Attempt}: Failed to fetch IP for server {ServerId}", i + 1, serverId);
                }
            }
        });
    }
}
