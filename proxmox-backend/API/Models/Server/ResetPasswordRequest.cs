using Sindika.AspNet.Validation.Attributes.General;

namespace ProxmoxProvisioner.API.API.Models.Server;

public class ResetPasswordRequest
{
    [Mandatory]
    public string Username { get; set; } = string.Empty;

    [Mandatory]
    public string NewPassword { get; set; } = string.Empty;
}
