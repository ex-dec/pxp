namespace ProxmoxProvisioner.API.API.Models.Database;

public class CreateDatabaseRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string Encoding { get; set; } = "UTF8";
}
