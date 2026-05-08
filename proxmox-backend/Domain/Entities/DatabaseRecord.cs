using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Domain.Entities;

[Table("dbs000_database")]
public class DatabaseRecord
{
    [Key]
    [Column("database_id")]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("database_name")]
    [MaxLength(63)]
    public string Name { get; set; } = string.Empty;

    [Column("database_description")]
    [MaxLength(500)]
    public string? Description { get; set; }

    [Column("database_encoding")]
    [MaxLength(20)]
    public string Encoding { get; set; } = "UTF8";

    [Column("database_ownerid")]
    [MaxLength(450)]
    public string OwnerId { get; set; } = string.Empty;

    [ForeignKey(nameof(OwnerId))]
    public AppUser? Owner { get; set; }

    [Column("database_isactive")]
    public bool IsActive { get; set; } = true;

    [Column("database_createddate")]
    public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

    [Column("database_updateddate")]
    public DateTimeOffset? UpdatedDate { get; set; }

    [Column("database_deleteddate")]
    public DateTimeOffset? DeletedDate { get; set; }

    [Column("database_createdby")]
    [MaxLength(255)]
    public string? CreatedBy { get; set; }

    [Column("database_updatedby")]
    [MaxLength(255)]
    public string? UpdatedBy { get; set; }

    [Column("database_deletedby")]
    [MaxLength(255)]
    public string? DeletedBy { get; set; }
}
