namespace ProxmoxProvisioner.API.Application.DTOs.Database;

public class DatabaseInfoDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Encoding { get; set; } = string.Empty;
    public string? OwnerName { get; set; }
    public string? OwnerId { get; set; }
    public long SizeBytes { get; set; }
    public int ActiveConnections { get; set; }
    public DateTimeOffset? CreatedDate { get; set; }
}
