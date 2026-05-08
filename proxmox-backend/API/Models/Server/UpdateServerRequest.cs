using Sindika.AspNet.Validation.Attributes.Number;

namespace ProxmoxProvisioner.API.Models.Server;

public class UpdateServerRequest
{
    [PositiveNumber]
    public int? Cores { get; set; }

    [PositiveNumber]
    public int? Ram { get; set; }

    [PositiveNumber]
    public int? Disk { get; set; }
}
