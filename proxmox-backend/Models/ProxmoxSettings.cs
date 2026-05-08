namespace ProxmoxProvisioner.API.Models;

public class ProxmoxSettings
{
    public string Host { get; set; } = string.Empty;
    public string Node { get; set; } = "pve";
    public string TokenId { get; set; } = string.Empty;
    public string TokenSecret { get; set; } = string.Empty;
    public int TemplateVmid { get; set; } = 105;
    public string StoragePool { get; set; } = "local-lvm";
    public string NetworkBridge { get; set; } = "vmbr0";
    public string NetworkGateway { get; set; } = string.Empty;
    public string NetworkSubnetSuffix { get; set; } = "/32";
    public string NetworkIpRangeStart { get; set; } = string.Empty;
    public string NetworkIpRangeEnd { get; set; } = string.Empty;
    public int VmidRangeStart { get; set; } = 1000;
    public int VmidRangeEnd { get; set; } = 9999;
    public bool UseCloudInit { get; set; } = true;
}
