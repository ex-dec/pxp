using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Domain.Entities;

[Table("dbs000_pveserver")]
public class PveServer
{
    [Key]
    [Column("pveserver_id")]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("pveserver_name")]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Column("pveserver_code")]
    [MaxLength(255)]
    public string Code { get; set; } = $"server_{Guid.CreateVersion7():N}";

    [Column("pveserver_ipaddress")]
    [MaxLength(64)]
    public string IpAddress { get; set; } = string.Empty;

    [Column("pveserver_status")]
    [MaxLength(50)]
    public string Status { get; set; } = "Provisioning";

    [Column("pveserver_ownerid")]
    [MaxLength(450)]
    public string OwnerId { get; set; } = string.Empty;

    [ForeignKey(nameof(OwnerId))]
    public AppUser? Owner { get; set; }

    [Column("pveserver_ram")]
    public int Ram { get; set; } // MB

    [Column("pveserver_cpucores")]
    public int CpuCores { get; set; }

    [Column("pveserver_disksize")]
    public int DiskSize { get; set; } // GB

    [Column("pveserver_proxmoxvmid")]
    public int ProxmoxVmid { get; set; }

    [Column("pveserver_isactive")]
    public bool IsActive { get; set; } = true;

    [Column("pveserver_createddate")]
    public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

    [Column("pveserver_updateddate")]
    public DateTimeOffset? UpdatedDate { get; set; }

    [Column("pveserver_deleteddate")]
    public DateTimeOffset? DeletedDate { get; set; }

    [Column("pveserver_createdby")]
    [MaxLength(255)]
    public string? CreatedBy { get; set; }

    [Column("pveserver_updatedby")]
    [MaxLength(255)]
    public string? UpdatedBy { get; set; }

    [Column("pveserver_deletedby")]
    [MaxLength(255)]
    public string? DeletedBy { get; set; }
}
