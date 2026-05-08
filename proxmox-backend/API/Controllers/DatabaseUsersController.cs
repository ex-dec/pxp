using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProxmoxProvisioner.API.API.Models.Database;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.RequestResponse;
using Sindika.AspNet.Authentication.Attributes;

namespace ProxmoxProvisioner.API.Controllers;

[ApiController]
[Route("api/v1/database-user")]
[Authorize(Roles = "Admin")]
[Page("database-user", "Database User Management")]
[PrivateScope]
public class DatabaseUsersController : BaseController
{
    private readonly IDatabaseManagementService _databaseService;

    public DatabaseUsersController(IDatabaseManagementService databaseService)
    {
        _databaseService = databaseService;
    }

    [Event("view")]
    [HttpGet]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _databaseService.GetAllUsersAsync(cancellationToken);
        return Ok(ResponseHelper.Success(users, "Get database users successfully"));
    }

    [Event("upsert")]
    [HttpPost]
    public async Task<IActionResult> CreateUser(
        [FromBody] BaseRequest<CreateDbUserRequest> request,
        CancellationToken cancellationToken)
    {
        await _databaseService.CreateUserAsync(
            request.Data.Username,
            request.Data.Password,
            request.Data.CanLogin,
            cancellationToken);

        if (request.Data.CreateDatabase)
        {
            var createdBy = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            
            await _databaseService.CreateDatabaseAsync(
                request.Data.Username,
                $"Database for user {request.Data.Username}",
                ownerId,
                "UTF8",
                createdBy,
                cancellationToken);

            await _databaseService.GrantPrivilegeAsync(
                request.Data.Username,
                request.Data.Username,
                "ALL",
                cancellationToken);
        }

        return Ok(ResponseHelper.Success<object?>(null, "Database user created successfully"));
    }

    [Event("delete")]
    [HttpDelete("{username}")]
    public async Task<IActionResult> DropUser(string username, CancellationToken cancellationToken)
    {
        await _databaseService.DropUserAsync(username, cancellationToken);
        return Ok(ResponseHelper.Success<object?>(null, "Database user dropped successfully"));
    }

    [Event("upsert")]
    [HttpPut("{username}/password")]
    public async Task<IActionResult> ResetPassword(
        string username,
        [FromBody] BaseRequest<ResetDbUserPasswordRequest> request,
        CancellationToken cancellationToken)
    {
        await _databaseService.ResetPasswordAsync(username, request.Data.NewPassword, cancellationToken);
        return Ok(ResponseHelper.Success<object?>(null, "Password reset successfully"));
    }
}
