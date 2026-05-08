namespace ProxmoxProvisioner.API.API.Models.Database;

public class GrantPrivilegeRequest
{
    public string Username { get; set; } = string.Empty;
    public string Privilege { get; set; } = "CONNECT";
}
