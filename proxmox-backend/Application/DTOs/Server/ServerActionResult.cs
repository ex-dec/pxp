using ProxmoxProvisioner.API.Domain.Entities;

namespace ProxmoxProvisioner.API.Application.DTOs.Server;

public class ServerActionResult
{
    public string Message { get; set; } = string.Empty;
    public PveServer? Server { get; set; }
}
