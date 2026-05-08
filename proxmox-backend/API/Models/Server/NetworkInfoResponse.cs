namespace ProxmoxProvisioner.API.Models.Server;

public class NetworkInfoResponse
{
    public string Gateway { get; set; } = string.Empty;
    public string SubnetSuffix { get; set; } = string.Empty;
    public List<string> AvailableIps { get; set; } = new();
    public List<string> UsedIps { get; set; } = new();
}
