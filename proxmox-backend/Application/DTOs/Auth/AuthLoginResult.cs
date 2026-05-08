namespace ProxmoxProvisioner.API.Application.DTOs.Auth;

public class AuthLoginResult
{
    public string AccessToken { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}
