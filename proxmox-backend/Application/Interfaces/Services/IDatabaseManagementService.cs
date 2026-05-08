using ProxmoxProvisioner.API.Application.DTOs.Database;

namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IDatabaseManagementService
{
    // Database
    Task<List<DatabaseInfoDto>> GetAllDatabasesAsync(CancellationToken cancellationToken = default);
    Task<DatabaseInfoDto> CreateDatabaseAsync(string name, string description, string ownerId, string encoding, string createdBy, CancellationToken cancellationToken = default);
    Task DropDatabaseAsync(string name, string deletedBy, CancellationToken cancellationToken = default);
    Task<DatabaseStatsDto> GetDatabaseStatsAsync(string name, CancellationToken cancellationToken = default);

    // Users
    Task<List<DbUserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task CreateUserAsync(string username, string password, bool canLogin, CancellationToken cancellationToken = default);
    Task DropUserAsync(string username, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(string username, string newPassword, CancellationToken cancellationToken = default);

    // Privileges
    Task<List<PrivilegeDto>> GetPrivilegesAsync(string databaseName, CancellationToken cancellationToken = default);
    Task GrantPrivilegeAsync(string databaseName, string username, string privilege, CancellationToken cancellationToken = default);
    Task RevokePrivilegeAsync(string databaseName, string username, CancellationToken cancellationToken = default);

    // Backup
    Task<List<BackupJobDto>> GetBackupJobsAsync(string databaseName, CancellationToken cancellationToken = default);
    Task<BackupJobDto> TriggerBackupAsync(string databaseName, string createdBy, CancellationToken cancellationToken = default);
    Task RestoreBackupAsync(Guid backupJobId, CancellationToken cancellationToken = default);
}
