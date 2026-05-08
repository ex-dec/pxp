namespace ProxmoxProvisioner.API.Application.DTOs.Server;

public class ServerUpdateParam
{
    public int? Cores { get; set; }
    public int? Ram { get; set; }
    public int? Disk { get; set; }
    public string UserId { get; set; } = string.Empty;
}
