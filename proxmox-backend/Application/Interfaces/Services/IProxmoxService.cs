using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IProxmoxService
{
    // VM Lifecycle
    Task<int> CloneTemplateAsync(string name, int cores, int memoryMb, int diskGb, CloudInitOptions ciOptions);
    Task<bool> StartVmAsync(int vmid);
    Task<bool> StopVmAsync(int vmid);
    Task<bool> DeleteVmAsync(int vmid);
    Task<bool> SetVmPasswordAsync(int vmid, string username, string password);
    
    // Status & Info
    Task<VmStatus> GetVmStatusAsync(int vmid);
    Task<string?> GetVmIpAddressAsync(int vmid);
    Task<List<string>> GetUsedIpAddressesAsync();
    
    // Resource Modification
    Task<bool> ResizeVmAsync(int vmid, int? cores, int? memoryMb, int? diskGb);
    
    // Validation
    Task<int> GetNextAvailableVmidAsync();
    Task<bool> IsVmidAvailableAsync(int vmid);
}

public class VmStatus
{
    public string Status { get; set; } = string.Empty; // running, stopped, paused
    public double CpuUsage { get; set; }
    public long MemoryUsed { get; set; }
    public long MemoryMax { get; set; }
    public long DiskRead { get; set; }
    public long DiskWrite { get; set; }
    public long NetIn { get; set; }
    public long NetOut { get; set; }
    public long Uptime { get; set; }
}

public class CloudInitOptions
{
    public string CiUser { get; set; } = "ubuntu";
    public string? CiPassword { get; set; }
    public string NetworkType { get; set; } = "dhcp";
    public string? IpAddress { get; set; }
    public string? Gateway { get; set; }
}
