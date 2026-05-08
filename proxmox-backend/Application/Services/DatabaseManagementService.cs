using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using ProxmoxProvisioner.API.Application.DTOs.Database;
using ProxmoxProvisioner.API.Application.Interfaces.Repositories;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Infrastructure.DataContext;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Application.Services;

public class DatabaseManagementService : IDatabaseManagementService
{
    private static readonly Regex ValidIdentifier = new(@"^[a-z_][a-z0-9_]{0,62}$", RegexOptions.Compiled);
    private static readonly HashSet<string> AllowedPrivileges = ["CONNECT", "CREATE", "TEMP", "ALL"];

    private readonly IPostgresConnectionService _connectionService;
    private readonly IDatabaseRecordRepository _databaseRecordRepository;
    private readonly ApplicationDbContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DatabaseManagementService> _logger;

    public DatabaseManagementService(
        IPostgresConnectionService connectionService,
        IDatabaseRecordRepository databaseRecordRepository,
        ApplicationDbContext context,
        IServiceScopeFactory scopeFactory,
        ILogger<DatabaseManagementService> logger)
    {
        _connectionService = connectionService;
        _databaseRecordRepository = databaseRecordRepository;
        _context = context;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string QuoteIdentifier(string name)
    {
        if (!ValidIdentifier.IsMatch(name))
            throw new ArgumentException($"Invalid identifier: '{name}'. Only lowercase letters, digits, and underscores allowed.");
        return $"\"{name}\"";
    }

    // PostgreSQL passwords are string literals in DDL — escape single quotes by doubling them.
    private static string EscapePasswordLiteral(string password) =>
        password.Replace("'", "''");

    private static string ValidatePrivilege(string privilege)
    {
        var upper = privilege.ToUpperInvariant();
        if (!AllowedPrivileges.Contains(upper))
            throw new ArgumentException($"Invalid privilege '{privilege}'. Allowed: {string.Join(", ", AllowedPrivileges)}");
        return upper;
    }

    // ── Databases ─────────────────────────────────────────────────────────────

    public async Task<List<DatabaseInfoDto>> GetAllDatabasesAsync(CancellationToken cancellationToken = default)
    {
        var records = await _databaseRecordRepository.GetAllActiveAsync(cancellationToken);
        var recordMap = records.ToDictionary(r => r.Name);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                d.datname,
                pg_encoding_to_char(d.encoding) AS encoding,
                pg_database_size(d.datname) AS size_bytes,
                (SELECT count(*) FROM pg_stat_activity sa WHERE sa.datname = d.datname) AS active_connections
            FROM pg_database d
            WHERE d.datistemplate = false
            ORDER BY d.datname
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var result = new List<DatabaseInfoDto>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var name = reader.GetString(0);
            recordMap.TryGetValue(name, out var record);

            result.Add(new DatabaseInfoDto
            {
                Name = name,
                Encoding = reader.GetString(1),
                SizeBytes = reader.GetInt64(2),
                ActiveConnections = (int)reader.GetInt64(3),
                Description = record?.Description,
                OwnerId = record?.OwnerId,
                OwnerName = record?.Owner?.UserName,
                CreatedDate = record?.CreatedDate
            });
        }

        return result;
    }

    public async Task<DatabaseInfoDto> CreateDatabaseAsync(
        string name, string description, string ownerId, string encoding, string createdBy,
        CancellationToken cancellationToken = default)
    {
        var quotedName = QuoteIdentifier(name);
        var quotedEncoding = EscapePasswordLiteral(encoding);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new NpgsqlCommand(
            $"CREATE DATABASE {quotedName} ENCODING '{quotedEncoding}'", conn);
        await cmd.ExecuteNonQueryAsync(cancellationToken);

        var record = new DatabaseRecord
        {
            Name = name,
            Description = description,
            OwnerId = ownerId,
            Encoding = encoding,
            CreatedBy = createdBy
        };

        await _databaseRecordRepository.AddAsync(record, cancellationToken);

        return new DatabaseInfoDto
        {
            Name = name,
            Description = description,
            Encoding = encoding,
            OwnerId = ownerId,
            CreatedDate = record.CreatedDate
        };
    }

    public async Task DropDatabaseAsync(string name, string deletedBy, CancellationToken cancellationToken = default)
    {
        var quotedName = QuoteIdentifier(name);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        // FORCE terminates existing connections before dropping
        await using var cmd = new NpgsqlCommand($"DROP DATABASE {quotedName} WITH (FORCE)", conn);
        await cmd.ExecuteNonQueryAsync(cancellationToken);

        await _databaseRecordRepository.SoftDeleteAsync(name, deletedBy, cancellationToken);
    }

    public async Task<DatabaseStatsDto> GetDatabaseStatsAsync(string name, CancellationToken cancellationToken = default)
    {
        QuoteIdentifier(name); // validate name

        await using var conn = _connectionService.CreateConnection(name);
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                pg_database_size(current_database()) AS size_bytes,
                (SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public') AS table_count,
                (SELECT count(*) FROM pg_stat_activity WHERE datname = current_database()) AS active_connections,
                (SELECT max(query_start) FROM pg_stat_activity WHERE datname = current_database()) AS last_activity
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
            return new DatabaseStatsDto { Name = name };

        return new DatabaseStatsDto
        {
            Name = name,
            SizeBytes = reader.GetInt64(0),
            TableCount = (int)reader.GetInt64(1),
            ActiveConnections = (int)reader.GetInt64(2),
            LastActivity = reader.IsDBNull(3) ? null : reader.GetFieldValue<DateTimeOffset>(3)
        };
    }

    // ── Users ─────────────────────────────────────────────────────────────────

    public async Task<List<DbUserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            SELECT rolname, rolsuper, rolcanlogin, rolcreatedb, rolvaliduntil
            FROM pg_roles
            WHERE rolname NOT LIKE 'pg_%'
            ORDER BY rolname
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var result = new List<DbUserDto>();
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new DbUserDto
            {
                Username = reader.GetString(0),
                IsSuperuser = reader.GetBoolean(1),
                CanLogin = reader.GetBoolean(2),
                CanCreateDb = reader.GetBoolean(3),
                ValidUntil = reader.IsDBNull(4) ? null : reader.GetFieldValue<DateTimeOffset>(4)
            });
        }

        return result;
    }

    public async Task CreateUserAsync(string username, string password, bool canLogin, CancellationToken cancellationToken = default)
    {
        var quotedUsername = QuoteIdentifier(username);
        var escapedPassword = EscapePasswordLiteral(password);
        var loginOption = canLogin ? "LOGIN" : "NOLOGIN";

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new NpgsqlCommand(
            $"CREATE USER {quotedUsername} WITH PASSWORD '{escapedPassword}' {loginOption}", conn);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DropUserAsync(string username, CancellationToken cancellationToken = default)
    {
        var quotedUsername = QuoteIdentifier(username);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        try
        {
            await using var cmd = new NpgsqlCommand($"DROP USER {quotedUsername}", conn);
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == "2BP01")
        {
            throw new ProxmoxProvisioner.API.Common.Exceptions.BadRequestAppException($"Cannot drop user '{username}' because some objects or databases depend on it. Please revoke their privileges and drop/reassign their databases first.");
        }
    }

    public async Task ResetPasswordAsync(string username, string newPassword, CancellationToken cancellationToken = default)
    {
        var quotedUsername = QuoteIdentifier(username);
        var escapedPassword = EscapePasswordLiteral(newPassword);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new NpgsqlCommand(
            $"ALTER USER {quotedUsername} WITH PASSWORD '{escapedPassword}'", conn);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    // ── Privileges ────────────────────────────────────────────────────────────

    public async Task<List<PrivilegeDto>> GetPrivilegesAsync(string databaseName, CancellationToken cancellationToken = default)
    {
        QuoteIdentifier(databaseName); // validate

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                COALESCE(r.rolname, 'public') AS grantee,
                a.privilege_type
            FROM pg_database d
            CROSS JOIN LATERAL aclexplode(COALESCE(d.datacl, acldefault('d', d.datdba))) a
            LEFT JOIN pg_roles r ON a.grantee = r.oid
            WHERE d.datname = @dbName
              AND COALESCE(r.rolname, 'public') NOT LIKE 'pg_%'
            ORDER BY grantee
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("dbName", databaseName);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var privilegeMap = new Dictionary<string, List<string>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var grantee = reader.GetString(0);
            var privilege = reader.GetString(1);

            if (!privilegeMap.ContainsKey(grantee))
                privilegeMap[grantee] = [];

            privilegeMap[grantee].Add(privilege);
        }

        return privilegeMap
            .Select(kv => new PrivilegeDto { Username = kv.Key, Privileges = kv.Value })
            .ToList();
    }

    public async Task GrantPrivilegeAsync(string databaseName, string username, string privilege, CancellationToken cancellationToken = default)
    {
        var quotedDb = QuoteIdentifier(databaseName);
        var quotedUser = QuoteIdentifier(username);
        var validPrivilege = ValidatePrivilege(privilege);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new NpgsqlCommand(
            $"GRANT {validPrivilege} ON DATABASE {quotedDb} TO {quotedUser}", conn);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RevokePrivilegeAsync(string databaseName, string username, CancellationToken cancellationToken = default)
    {
        var quotedDb = QuoteIdentifier(databaseName);
        var quotedUser = QuoteIdentifier(username);

        await using var conn = _connectionService.CreateConnection();
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new NpgsqlCommand(
            $"REVOKE ALL ON DATABASE {quotedDb} FROM {quotedUser}", conn);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    // ── Backup / Restore ──────────────────────────────────────────────────────

    public async Task<List<BackupJobDto>> GetBackupJobsAsync(string databaseName, CancellationToken cancellationToken = default)
    {
        var jobs = await _context.BackupJobs
            .Where(bj => bj.DatabaseName == databaseName)
            .OrderByDescending(bj => bj.CreatedDate)
            .ToListAsync(cancellationToken);

        return jobs.Select(BackupJobDto.FromEntity).ToList();
    }

    public async Task<BackupJobDto> TriggerBackupAsync(string databaseName, string createdBy, CancellationToken cancellationToken = default)
    {
        QuoteIdentifier(databaseName); // validate

        var job = new BackupJob
        {
            DatabaseName = databaseName,
            Status = BackupStatus.Pending,
            CreatedBy = createdBy
        };

        _context.BackupJobs.Add(job);
        await _context.SaveChangesAsync(cancellationToken);

        // Run backup asynchronously — do not await so the request returns immediately
        _ = RunBackupInBackgroundAsync(job.Id, databaseName);

        return BackupJobDto.FromEntity(job);
    }

    public async Task RestoreBackupAsync(Guid backupJobId, CancellationToken cancellationToken = default)
    {
        var job = await _context.BackupJobs.FindAsync([backupJobId], cancellationToken)
            ?? throw new ArgumentException($"Backup job {backupJobId} not found.");

        if (job.Status != BackupStatus.Completed || (
            string.IsNullOrEmpty(job.StorageObjectKey) &&
            string.IsNullOrEmpty(job.FilePath)))
            throw new InvalidOperationException("Backup job is not in a completed state or file is missing.");

        job.Status = BackupStatus.Running;
        job.ErrorMessage = null;
        await _context.SaveChangesAsync(cancellationToken);

        _ = RunRestoreInBackgroundAsync(job.Id, job.DatabaseName, job.StorageObjectKey, job.FilePath);
    }

    private async Task RunBackupInBackgroundAsync(Guid jobId, string databaseName)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var backupWorker = scope.ServiceProvider.GetRequiredService<DatabaseBackupWorker>();
            await backupWorker.ExecuteBackupAsync(jobId, databaseName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error while running backup job {JobId}", jobId);
        }
    }

    private async Task RunRestoreInBackgroundAsync(
        Guid jobId,
        string databaseName,
        string? storageObjectKey,
        string? filePath)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var backupWorker = scope.ServiceProvider.GetRequiredService<DatabaseBackupWorker>();
            await backupWorker.ExecuteRestoreAsync(jobId, databaseName, storageObjectKey, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error while running restore job {JobId}", jobId);
        }
    }
}
