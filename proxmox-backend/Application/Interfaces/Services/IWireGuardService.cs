namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IWireGuardService
{
    Task<WireGuardClientData> CreateClientAsync(string name);
    Task<WireGuardClientData> GetClientAsync(string wgClientId);
    Task<IReadOnlyList<WireGuardClientData>> GetClientsAsync();
    Task EnableClientAsync(string wgClientId);
    Task DisableClientAsync(string wgClientId);
    Task DeleteClientAsync(string wgClientId);
    Task<string> GetConfigurationAsync(string wgClientId);
    Task<string> GetQrCodeSvgAsync(string wgClientId);
}

public class WireGuardClientData
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public int Id { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("ipv4Address")]
    public string? Ipv4Address { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("ipv6Address")]
    public string? Ipv6Address { get; set; }
}
