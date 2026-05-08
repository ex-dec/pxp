using System.ComponentModel.DataAnnotations;

namespace ProxmoxProvisioner.API.API.Models.User;

public class UpdateUserRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
