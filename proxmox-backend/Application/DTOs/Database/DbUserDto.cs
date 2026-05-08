namespace ProxmoxProvisioner.API.Application.DTOs.Database;

public class DbUserDto
{
    public string Username { get; set; } = string.Empty;
    public bool IsSuperuser { get; set; }
    public bool CanLogin { get; set; }
    public bool CanCreateDb { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
}
