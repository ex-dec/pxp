using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProxmoxProvisioner.API.API.Models.User;
using ProxmoxProvisioner.API.Common.Exceptions;
using ProxmoxProvisioner.API.Common.RequestResponse;
using ProxmoxProvisioner.API.Models;
using Sindika.AspNet.Authentication.Attributes;

namespace ProxmoxProvisioner.API.Controllers;

[ApiController]
[Route("api/v1/user")]
[Authorize(Roles = "Admin")]
[Page("user", "User Management")]
[PrivateScope]
public class UsersController : BaseController
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<UsersController> _logger;

    public UsersController(UserManager<AppUser> userManager, ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    [Event("view")]
    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _userManager.Users.ToListAsync();

        var userDtos = new List<UserDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            userDtos.Add(new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                Role = roles.FirstOrDefault() ?? "User"
            });
        }

        return Ok(ResponseHelper.Success(userDtos, "Get users successfully"));
    }

    [Event("upsert")]
    [HttpPatch("{id}/role")]
    public async Task<IActionResult> UpdateUserRole(
        string id,
        [FromBody] BaseRequest<UpdateUserRoleRequest> request)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Self-demotion protection
        if (id == currentUserId)
        {
            throw new BadRequestAppException("You cannot change your own role.");
        }

        var allowedRoles = new[] { "Admin", "User" };
        var targetRole = request.Data.Role;

        if (!allowedRoles.Contains(targetRole))
        {
            throw new BadRequestAppException($"Invalid role. Allowed values: {string.Join(", ", allowedRoles)}");
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            throw new NotFoundAppException("User not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        // Opsi A: Block demotion of any Admin via UI
        if (currentRoles.Contains("Admin") && targetRole == "User")
        {
            throw new BadRequestAppException("Admin accounts cannot be demoted via the UI. Please contact your system administrator.");
        }

        _logger.LogInformation("Admin {AdminId} is changing role of user {UserId} to {Role}",
            currentUserId, id, targetRole);

        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, targetRole);

        var updatedDto = new UserDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            UserName = user.UserName ?? string.Empty,
            Role = targetRole
        };

        return Ok(ResponseHelper.Success(updatedDto, $"User role updated to {targetRole} successfully."));
    }

    [Event("upsert")]
    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] BaseRequest<CreateUserRequest> request)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var existingUser = await _userManager.FindByEmailAsync(request.Data.Email);
        if (existingUser != null)
        {
            throw new BadRequestAppException("A user with this email already exists.");
        }

        var user = new AppUser
        {
            UserName = request.Data.Email,
            Email = request.Data.Email
        };

        var result = await _userManager.CreateAsync(user, request.Data.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new BadRequestAppException($"Failed to create user: {errors}");
        }

        await _userManager.AddToRoleAsync(user, "User");

        _logger.LogInformation("Admin {AdminId} created new user {UserId} ({Email})",
            currentUserId, user.Id, user.Email);

        var dto = new UserDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            UserName = user.UserName ?? string.Empty,
            Role = "User"
        };

        return Created("", ResponseHelper.Success(dto, "User created successfully."));
    }
}
