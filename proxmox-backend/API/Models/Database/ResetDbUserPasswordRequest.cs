namespace ProxmoxProvisioner.API.API.Models.Database;

public class ResetDbUserPasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}
