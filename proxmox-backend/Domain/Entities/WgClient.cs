using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Domain.Entities;

[Table("dbs000_wg_client")]
public class WgClient
{
    [Key]
    [Column("wgclient_id")]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("wgclient_wgid")]
    [MaxLength(255)]
    public string WgClientId { get; set; } = string.Empty;

    [Column("wgclient_name")]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Column("wgclient_ownerid")]
    [MaxLength(450)]
    public string OwnerId { get; set; } = string.Empty;

    [ForeignKey(nameof(OwnerId))]
    public AppUser? Owner { get; set; }

    [Column("wgclient_createdat")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Column("wgclient_isactive")]
    public bool IsActive { get; set; } = true;

    [Column("wgclient_deleteddate")]
    public DateTimeOffset? DeletedDate { get; set; }
}
