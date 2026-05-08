namespace ProxmoxProvisioner.API.Application.DTOs.Database;

public class DatabaseStatsDto
{
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int TableCount { get; set; }
    public int ActiveConnections { get; set; }
    public DateTimeOffset? LastActivity { get; set; }
}
