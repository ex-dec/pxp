using ProxmoxProvisioner.API.Domain.Entities;

namespace ProxmoxProvisioner.API.Application.DTOs.Database;

public class BackupJobDto
{
    public Guid Id { get; set; }
    public string DatabaseName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? StorageProvider { get; set; }
    public string? StorageObjectKey { get; set; }
    public long? FileSizeBytes { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedDate { get; set; }
    public DateTimeOffset? CompletedDate { get; set; }
    public string? CreatedBy { get; set; }

    public static BackupJobDto FromEntity(BackupJob entity) => new()
    {
        Id = entity.Id,
        DatabaseName = entity.DatabaseName,
        Status = entity.Status.ToString(),
        StorageProvider = entity.StorageProvider,
        StorageObjectKey = entity.StorageObjectKey,
        FileSizeBytes = entity.FileSizeBytes,
        ErrorMessage = entity.ErrorMessage,
        CreatedDate = entity.CreatedDate,
        CompletedDate = entity.CompletedDate,
        CreatedBy = entity.CreatedBy
    };
}
