using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.Exceptions;

namespace ProxmoxProvisioner.API.Application.Services;

public class WgTunnelService : IWgTunnelService
{
    private readonly IWireGuardService _wireGuardService;
    private readonly ILogger<WgTunnelService> _logger;

    public WgTunnelService(
        IWireGuardService wireGuardService,
        ILogger<WgTunnelService> logger)
    {
        _wireGuardService = wireGuardService;
        _logger = logger;
    }

    public async Task<WgTunnelDto> CreateTunnelAsync(
        string name,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating tunnel {Name} for user {OwnerId}", name, ownerId);

        var normalizedName = name.Trim().ToLowerInvariant();
        var clients = await _wireGuardService.GetClientsAsync();
        if (clients.Any(client => client.Name.Trim().ToLowerInvariant() == normalizedName))
            throw new BadRequestAppException("Tunnel name already exists. Please choose another name.");

        var client = await _wireGuardService.CreateClientAsync(name);
        var clientId = client.Id.ToString();

        return new WgTunnelDto
        {
            Id = clientId,
            Name = client.Name,
            WgClientId = clientId,
            Enabled = client.Enabled,
            Address = client.Ipv4Address ?? string.Empty,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public async Task<List<WgTunnelDto>> GetMyTunnelsAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting tunnels for user {OwnerId}", ownerId);
        var clients = await _wireGuardService.GetClientsAsync();

        return clients
            .Where(client => client.Id > 0)
            .Select(client => new WgTunnelDto
            {
                Id = client.Id.ToString(),
                Name = client.Name,
                WgClientId = client.Id.ToString(),
                Enabled = client.Enabled,
                Address = client.Ipv4Address ?? string.Empty,
                CreatedAt = DateTimeOffset.UtcNow
            })
            .ToList();
    }

    public async Task EnableTunnelAsync(
        string localId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        await _wireGuardService.EnableClientAsync(localId);
        _logger.LogInformation("Enabled tunnel {ClientId}", localId);
    }

    public async Task DisableTunnelAsync(
        string localId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        await _wireGuardService.DisableClientAsync(localId);
        _logger.LogInformation("Disabled tunnel {ClientId}", localId);
    }

    public async Task DeleteTunnelAsync(
        string localId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        await _wireGuardService.DeleteClientAsync(localId);
        _logger.LogInformation("Deleted tunnel {ClientId}", localId);
    }

    public async Task<string> GetConfigAsync(
        string localId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        return await _wireGuardService.GetConfigurationAsync(localId);
    }

    public async Task<string> GetQrCodeAsync(
        string localId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        return await _wireGuardService.GetQrCodeSvgAsync(localId);
    }
}
