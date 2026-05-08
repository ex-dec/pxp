using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.Number;

namespace ProxmoxProvisioner.API.Models.Server;

public class CreateServerRequest
{
    [Mandatory]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [PositiveNumber]
    public int Cores { get; set; }

    [PositiveNumber]
    public int Ram { get; set; }

    [PositiveNumber]
    public int Disk { get; set; }

    [Mandatory]
    [MaxLength(255)]
    public string CiUser { get; set; } = "ubuntu";

    [MaxLength(255)]
    public string? CiPassword { get; set; }

    [Mandatory]
    [MaxLength(50)]
    public string NetworkType { get; set; } = "dhcp"; // "dhcp" or "static"

    [MaxLength(255)]
    public string? IpAddress { get; set; }

    [MaxLength(255)]
    public string? Gateway { get; set; }
}
