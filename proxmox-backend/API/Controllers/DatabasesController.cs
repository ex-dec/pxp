using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProxmoxProvisioner.API.API.Models.Database;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.RequestResponse;
using Sindika.AspNet.Authentication.Attributes;

namespace ProxmoxProvisioner.API.Controllers;

[ApiController]
[Route("api/v1/database")]
[Authorize(Roles = "Admin")]
[Page("database", "Database Management")]
[PrivateScope]
public class DatabasesController : BaseController
{
    private readonly IDatabaseManagementService _databaseService;

    public DatabasesController(IDatabaseManagementService databaseService)
    {
        _databaseService = databaseService;
    }

    [Event("view")]
    [HttpGet]
    public async Task<IActionResult> GetDatabases(CancellationToken cancellationToken)
    {
        var databases = await _databaseService.GetAllDatabasesAsync(cancellationToken);
        return Ok(ResponseHelper.Success(databases, "Get databases successfully"));
    }

    [Event("upsert")]
    [HttpPost]
    public async Task<IActionResult> CreateDatabase(
        [FromBody] BaseRequest<CreateDatabaseRequest> request,
        CancellationToken cancellationToken)
    {
        var createdBy = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var db = await _databaseService.CreateDatabaseAsync(
            request.Data.Name,
            request.Data.Description ?? string.Empty,
            request.Data.OwnerId,
            request.Data.Encoding,
            createdBy,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetDatabaseStats),
            new { name = db.Name },
            ResponseHelper.Success(db, "Database created successfully"));
    }

    [Event("delete")]
    [HttpDelete("{name}")]
    public async Task<IActionResult> DropDatabase(string name, CancellationToken cancellationToken)
    {
        var deletedBy = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        await _databaseService.DropDatabaseAsync(name, deletedBy, cancellationToken);
        return Ok(ResponseHelper.Success<object?>(null, "Database dropped successfully"));
    }

    [Event("view")]
    [HttpGet("{name}/stats")]
    public async Task<IActionResult> GetDatabaseStats(string name, CancellationToken cancellationToken)
    {
        var stats = await _databaseService.GetDatabaseStatsAsync(name, cancellationToken);
        return Ok(ResponseHelper.Success(stats, "Get database stats successfully"));
    }

    // ── Privileges ────────────────────────────────────────────────────────────

    [Event("view")]
    [HttpGet("{name}/privilege")]
    public async Task<IActionResult> GetPrivileges(string name, CancellationToken cancellationToken)
    {
        var privileges = await _databaseService.GetPrivilegesAsync(name, cancellationToken);
        return Ok(ResponseHelper.Success(privileges, "Get privileges successfully"));
    }

    [Event("upsert")]
    [HttpPost("{name}/privilege/grant")]
    public async Task<IActionResult> GrantPrivilege(
        string name,
        [FromBody] BaseRequest<GrantPrivilegeRequest> request,
        CancellationToken cancellationToken)
    {
        await _databaseService.GrantPrivilegeAsync(name, request.Data.Username, request.Data.Privilege, cancellationToken);
        return Ok(ResponseHelper.Success<object?>(null, "Privilege granted successfully"));
    }

    [Event("delete")]
    [HttpDelete("{name}/privilege/revoke/{username}")]
    public async Task<IActionResult> RevokePrivilege(string name, string username, CancellationToken cancellationToken)
    {
        await _databaseService.RevokePrivilegeAsync(name, username, cancellationToken);
        return Ok(ResponseHelper.Success<object?>(null, "Privilege revoked successfully"));
    }

    // ── Backup ────────────────────────────────────────────────────────────────

    [Event("view")]
    [HttpGet("{name}/backup")]
    public async Task<IActionResult> GetBackupJobs(string name, CancellationToken cancellationToken)
    {
        var jobs = await _databaseService.GetBackupJobsAsync(name, cancellationToken);
        return Ok(ResponseHelper.Success(jobs, "Get backup jobs successfully"));
    }

    [Event("upsert")]
    [HttpPost("{name}/backup")]
    public async Task<IActionResult> TriggerBackup(string name, CancellationToken cancellationToken)
    {
        var createdBy = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var job = await _databaseService.TriggerBackupAsync(name, createdBy, cancellationToken);
        return Ok(ResponseHelper.Success(job, "Backup triggered successfully"));
    }

    [Event("upsert")]
    [HttpPost("{name}/backup/{backupId:guid}/restore")]
    public async Task<IActionResult> RestoreBackup(string name, Guid backupId, CancellationToken cancellationToken)
    {
        await _databaseService.RestoreBackupAsync(backupId, cancellationToken);
        return Ok(ResponseHelper.Success<object?>(null, "Restore initiated successfully"));
    }
}
