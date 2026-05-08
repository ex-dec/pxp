using ProxmoxProvisioner.API.Application.DTOs.Auth;
using ProxmoxProvisioner.API.Models.Auth;

namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthLoginResult?> LoginAsync(LoginRequest request);
}
