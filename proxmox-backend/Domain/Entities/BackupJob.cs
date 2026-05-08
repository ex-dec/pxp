using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProxmoxProvisioner.API.Domain.Entities;

public enum BackupStatus
{
    Pending,
    Running,
    Completed,
    Failed
}

[Table("dbs000_backupjob")]
public class BackupJob
{
    [Key]
    [Column("backupjob_id")]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("backupjob_databasename")]
    [MaxLength(63)]
    public string DatabaseName { get; set; } = string.Empty;

    [Column("backupjob_status")]
    public BackupStatus Status { get; set; } = BackupStatus.Pending;

    [Column("backupjob_filepath")]
    [MaxLength(1000)]
    public string? FilePath { get; set; }

    [Column("backupjob_storageprovider")]
    [MaxLength(100)]
    public string? StorageProvider { get; set; }

    [Column("backupjob_storageobjectkey")]
    [MaxLength(1000)]
    public string? StorageObjectKey { get; set; }

    [Column("backupjob_filesizebytes")]
    public long? FileSizeBytes { get; set; }

    [Column("backupjob_errormessage")]
    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    [Column("backupjob_createddate")]
    public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

    [Column("backupjob_completeddate")]
    public DateTimeOffset? CompletedDate { get; set; }

    [Column("backupjob_createdby")]
    [MaxLength(255)]
    public string? CreatedBy { get; set; }
}
