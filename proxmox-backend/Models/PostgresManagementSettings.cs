namespace ProxmoxProvisioner.API.Models;

public class PostgresManagementSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 5432;
    public string Username { get; set; } = "postgres";
    public string Password { get; set; } = string.Empty;
    public string SslMode { get; set; } = "Prefer";
    public string BackupDirectory { get; set; } = "/var/backups/proxmox-provisioner";
}
