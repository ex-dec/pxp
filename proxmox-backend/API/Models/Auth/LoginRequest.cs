using Sindika.AspNet.Validation.Attributes.General;

namespace ProxmoxProvisioner.API.Models.Auth;

public class LoginRequest
{
    [Mandatory]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Mandatory]
    [MaxLength(255)]
    public string Password { get; set; } = string.Empty;
}
