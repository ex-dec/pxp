using System.ComponentModel.DataAnnotations;

namespace ProxmoxProvisioner.API.API.Models.User;

public class CreateUserRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
