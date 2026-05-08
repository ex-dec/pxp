using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Infrastructure.DataContext;
using ProxmoxProvisioner.API.Models;
using Sindika.AspNet.Storage.Interfaces;

namespace ProxmoxProvisioner.API.Application.Services;

public class DatabaseBackupWorker
{
    private const string FallbackStorageProvider = "MinIO";

    private readonly ApplicationDbContext _context;
    private readonly IStorageService _storageService;
    private readonly PostgresManagementSettings _settings;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseBackupWorker> _logger;

    public DatabaseBackupWorker(
        ApplicationDbContext context,
        IStorageService storageService,
        IOptions<PostgresManagementSettings> settings,
        IConfiguration configuration,
        ILogger<DatabaseBackupWorker> logger)
    {
        _context = context;
        _storageService = storageService;
        _settings = settings.Value;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task ExecuteBackupAsync(Guid jobId, string databaseName)
    {
        var job = await _context.BackupJobs.FindAsync(jobId);
        if (job is null) return;

        string? tempFilePath = null;

        try
        {
            job.Status = BackupStatus.Running;
            job.ErrorMessage = null;
            await _context.SaveChangesAsync();

            var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd_HHmmss");
            tempFilePath = BuildTempDumpPath(databaseName, jobId, timestamp);

            await RunPgDumpAsync(databaseName, tempFilePath);

            var objectKey = BuildStorageObjectKey(databaseName, jobId, timestamp);
            await using (var fileStream = File.OpenRead(tempFilePath))
            {
                await _storageService.UploadFile(objectKey, fileStream);
            }

            job.Status = BackupStatus.Completed;
            job.StorageProvider = ResolveStorageProvider();
            job.StorageObjectKey = objectKey;
            job.FilePath = null;
            job.FileSizeBytes = new FileInfo(tempFilePath).Length;
            job.CompletedDate = DateTimeOffset.UtcNow;
            job.ErrorMessage = null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database backup failed for job {JobId}", jobId);
            job.Status = BackupStatus.Failed;
            job.ErrorMessage = ex.Message;
            job.CompletedDate = DateTimeOffset.UtcNow;
        }
        finally
        {
            DeleteTempFile(tempFilePath);
            await _context.SaveChangesAsync();
        }
    }

    public async Task ExecuteRestoreAsync(
        Guid jobId,
        string databaseName,
        string? storageObjectKey,
        string? legacyFilePath)
    {
        var job = await _context.BackupJobs.FindAsync(jobId);
        if (job is null) return;

        string? tempFilePath = null;
        var shouldDeleteTempFile = false;

        try
        {
            job.ErrorMessage = null;
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(storageObjectKey))
            {
                var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd_HHmmss");
                tempFilePath = BuildTempRestorePath(databaseName, jobId, timestamp);
                shouldDeleteTempFile = true;

                await using var storageStream = await _storageService.GetFile(storageObjectKey);
                await using var fileStream = File.Create(tempFilePath);
                await storageStream.CopyToAsync(fileStream);
            }
            else if (!string.IsNullOrWhiteSpace(legacyFilePath))
            {
                tempFilePath = legacyFilePath;
            }
            else
            {
                throw new InvalidOperationException("Backup job does not contain a valid storage object or legacy file path.");
            }

            await RunPgRestoreAsync(databaseName, tempFilePath);

            job.Status = BackupStatus.Completed;
            job.CompletedDate = DateTimeOffset.UtcNow;
            job.ErrorMessage = null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database restore failed for job {JobId}", jobId);
            job.Status = BackupStatus.Failed;
            job.ErrorMessage = ex.Message;
            job.CompletedDate = DateTimeOffset.UtcNow;
        }
        finally
        {
            if (shouldDeleteTempFile)
            {
                DeleteTempFile(tempFilePath);
            }

            await _context.SaveChangesAsync();
        }
    }

    private string BuildTempDumpPath(string databaseName, Guid jobId, string timestamp)
    {
        var directory = Path.Combine(_settings.BackupDirectory, databaseName);
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, $"{timestamp}_{jobId}.dump");
    }

    private string BuildTempRestorePath(string databaseName, Guid jobId, string timestamp)
    {
        var directory = Path.Combine(_settings.BackupDirectory, databaseName, "restore");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, $"{timestamp}_{jobId}.dump");
    }

    private static string BuildStorageObjectKey(string databaseName, Guid jobId, string timestamp) =>
        $"database-backups/{databaseName}/{timestamp}_{jobId}.dump";

    private string ResolveStorageProvider() =>
        _configuration["Storage:Provider"] ?? FallbackStorageProvider;

    private async Task RunPgDumpAsync(string databaseName, string filePath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "pg_dump",
            Arguments = $"-h {_settings.Host} -p {_settings.Port} -U {_settings.Username} -Fc -f \"{filePath}\" {databaseName}",
            RedirectStandardError = true,
            UseShellExecute = false
        };
        psi.Environment["PGPASSWORD"] = _settings.Password;

        using var process = Process.Start(psi)!;
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new Exception(stderr);
        }
    }

    private async Task RunPgRestoreAsync(string databaseName, string filePath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "pg_restore",
            Arguments = $"-h {_settings.Host} -p {_settings.Port} -U {_settings.Username} -d {databaseName} --clean \"{filePath}\"",
            RedirectStandardError = true,
            UseShellExecute = false
        };
        psi.Environment["PGPASSWORD"] = _settings.Password;

        using var process = Process.Start(psi)!;
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new Exception(stderr);
        }
    }

    private static void DeleteTempFile(string? tempFilePath)
    {
        if (string.IsNullOrWhiteSpace(tempFilePath) || !File.Exists(tempFilePath))
        {
            return;
        }

        File.Delete(tempFilePath);
    }
}
