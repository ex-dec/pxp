namespace ProxmoxProvisioner.API.Application.DTOs.Server;

public class ServerCreateParam
{
    public string Name { get; set; } = string.Empty;
    public int Cores { get; set; }
    public int Ram { get; set; }
    public int Disk { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string CiUser { get; set; } = "ubuntu";
    public string? CiPassword { get; set; }
    public string NetworkType { get; set; } = "dhcp";
    public string? IpAddress { get; set; }
    public string? Gateway { get; set; }
}
