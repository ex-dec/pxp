namespace ProxmoxProvisioner.API.Application.DTOs.Database;

public class PrivilegeDto
{
    public string Username { get; set; } = string.Empty;
    public List<string> Privileges { get; set; } = [];
}
