namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IWgTunnelService
{
    Task<WgTunnelDto> CreateTunnelAsync(string name, string ownerId, CancellationToken cancellationToken = default);
    Task<List<WgTunnelDto>> GetMyTunnelsAsync(string ownerId, CancellationToken cancellationToken = default);
    Task EnableTunnelAsync(string localId, string ownerId, CancellationToken cancellationToken = default);
    Task DisableTunnelAsync(string localId, string ownerId, CancellationToken cancellationToken = default);
    Task DeleteTunnelAsync(string localId, string ownerId, CancellationToken cancellationToken = default);
    Task<string> GetConfigAsync(string localId, string ownerId, CancellationToken cancellationToken = default);
    Task<string> GetQrCodeAsync(string localId, string ownerId, CancellationToken cancellationToken = default);
}

public class WgTunnelDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string WgClientId { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public string Address { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
