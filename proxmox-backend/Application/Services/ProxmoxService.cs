using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.Exceptions;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Application.Services;

public class ProxmoxService : IProxmoxService
{
    private readonly HttpClient _httpClient;
    private readonly ProxmoxSettings _settings;
    private readonly ILogger<ProxmoxService> _logger;

    public ProxmoxService(
        HttpClient httpClient,
        IOptions<ProxmoxSettings> settings,
        ILogger<ProxmoxService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;

        // Configure HttpClient
        _httpClient.BaseAddress = new Uri(_settings.Host);
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("PVEAPIToken", 
                $"{_settings.TokenId}={_settings.TokenSecret}");
    }

    public async Task<int> CloneTemplateAsync(string name, int cores, int memoryMb, int diskGb, CloudInitOptions ciOptions)
    {
        var newVmid = await GetNextAvailableVmidAsync();
        
        _logger.LogInformation("Cloning template {TemplateVmid} to new VM {NewVmid} with name {Name}", 
            _settings.TemplateVmid, newVmid, name);
        
        // Clone from template
        var cloneParams = new Dictionary<string, string>
        {
            ["newid"] = newVmid.ToString(),
            ["name"] = name,
            ["full"] = "1", // Full clone, not linked
            ["target"] = _settings.Node,
            ["storage"] = _settings.StoragePool
        };

        var response = await _httpClient.PostAsync(
            $"/api2/json/nodes/{_settings.Node}/qemu/{_settings.TemplateVmid}/clone",
            new FormUrlEncodedContent(cloneParams));

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("Failed to clone template: {Error}", error);
            throw new InternalServerErrorAppException($"Failed to clone template: {error}");
        }

        // Wait for clone task to complete
        var taskResult = await response.Content.ReadFromJsonAsync<ProxmoxTaskResponse>();
        await WaitForTaskAsync(taskResult!.Data);

        // Configure VM resources
        await ConfigureVmAsync(newVmid, cores, memoryMb, diskGb, ciOptions);

        // Start VM
        await StartVmAsync(newVmid);

        _logger.LogInformation("Successfully created and started VM {Vmid}", newVmid);
        
        return newVmid;
    }

    private async Task ConfigureVmAsync(int vmid, int cores, int memoryMb, int diskGb, CloudInitOptions ciOptions)
    {
        _logger.LogInformation("Configuring VM {Vmid} with {Cores} cores, {Memory}MB RAM", 
            vmid, cores, memoryMb);

        var configParams = new Dictionary<string, string>
        {
            ["cores"] = cores.ToString(),
            ["memory"] = memoryMb.ToString(),
            ["net0"] = $"virtio,bridge={_settings.NetworkBridge}"
        };

        // Add cloud-init config if enabled
        if (_settings.UseCloudInit)
        {
            if (ciOptions.NetworkType.ToLower() == "static" && !string.IsNullOrEmpty(ciOptions.IpAddress) && !string.IsNullOrEmpty(ciOptions.Gateway))
            {
                configParams["ipconfig0"] = $"ip={ciOptions.IpAddress},gw={ciOptions.Gateway}";
            }
            else
            {
                configParams["ipconfig0"] = "ip=dhcp";
            }

            if (!string.IsNullOrEmpty(ciOptions.CiUser))
            {
                configParams["ciuser"] = ciOptions.CiUser;
            }

            if (!string.IsNullOrEmpty(ciOptions.CiPassword))
            {
                configParams["cipassword"] = ciOptions.CiPassword;
            }

            configParams["sshkeys"] = ""; // Add SSH keys if needed
        }

        var response = await _httpClient.PutAsync(
            $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/config",
            new FormUrlEncodedContent(configParams));

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to configure VM {Vmid}: {Error}", vmid, error);
        }

        // Resize disk if needed (increase from template size)
        if (diskGb > 0)
        {
            try
            {
                await _httpClient.PutAsync(
                    $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/resize",
                    new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["disk"] = "scsi0",
                        ["size"] = $"+{diskGb}G" // Increase by diskGb
                    }));
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Could not resize disk for VM {Vmid}: {Error}", vmid, ex.Message);
            }
        }
    }

    public async Task<bool> StartVmAsync(int vmid)
    {
        _logger.LogInformation("Starting VM {Vmid}", vmid);
        
        var response = await _httpClient.PostAsync(
            $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/status/start",
            null);
        
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> StopVmAsync(int vmid)
    {
        _logger.LogInformation("Stopping VM {Vmid}", vmid);
        
        var response = await _httpClient.PostAsync(
            $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/status/stop",
            null);
        
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteVmAsync(int vmid)
    {
        _logger.LogInformation("Deleting VM {Vmid}", vmid);
        
        // Stop VM first if running
        try
        {
            await StopVmAsync(vmid);
            await Task.Delay(3000); // Wait for graceful shutdown
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not stop VM {Vmid} before deletion: {Error}", vmid, ex.Message);
        }

        var response = await _httpClient.DeleteAsync(
            $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}");
        
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> SetVmPasswordAsync(int vmid, string username, string password)
    {
        _logger.LogInformation("Resetting password for user {Username} on VM {Vmid}", username, vmid);

        var response = await _httpClient.PostAsync(
            $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/agent/set-user-password",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = username,
                ["password"] = password
            }));

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to reset password on VM {Vmid}: {Error}", vmid, error);
            return false;
        }

        return true;
    }

    public async Task<VmStatus> GetVmStatusAsync(int vmid)
    {
        var response = await _httpClient.GetFromJsonAsync<ProxmoxResponse<VmStatusData>>(
            $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/status/current");

        if (response?.Data == null)
        {
            throw new NotFoundAppException($"Could not get status for VM {vmid}");
        }

        return new VmStatus
        {
            Status = response.Data.Status,
            CpuUsage = response.Data.Cpu,
            MemoryUsed = response.Data.Mem,
            MemoryMax = response.Data.Maxmem,
            Uptime = response.Data.Uptime
        };
    }

    public async Task<string?> GetVmIpAddressAsync(int vmid)
    {
        try
        {
            // Wait a bit for QEMU agent to be ready
            await Task.Delay(2000);
            
            var response = await _httpClient.GetFromJsonAsync<ProxmoxResponse<AgentResult>>(
                $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/agent/network-get-interfaces");

            if (response?.Data?.Result == null) return null;

            // Find IPv4 address (exclude loopback)
            foreach (var iface in response.Data.Result)
            {
                if (iface.Name == "lo") continue;
                var ipv4 = iface.IpAddresses?.FirstOrDefault(ip => ip.IpAddressType == "ipv4" && !ip.IpAddress.StartsWith("127."));
                if (ipv4 != null) return ipv4.IpAddress;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not get IP address for VM {Vmid}: {Error}", vmid, ex.Message);
        }
        return null;
    }

    public async Task<List<string>> GetUsedIpAddressesAsync()
    {
        var usedIps = new List<string>();
        
        try
        {
            var vmsResponse = await _httpClient.GetFromJsonAsync<ProxmoxResponse<VmListItem[]>>(
                $"/api2/json/nodes/{_settings.Node}/qemu");

            if (vmsResponse?.Data != null)
            {
                foreach (var vm in vmsResponse.Data)
                {
                    try
                    {
                        var configResponse = await _httpClient.GetFromJsonAsync<ProxmoxResponse<VmConfig>>(
                            $"/api2/json/nodes/{_settings.Node}/qemu/{vm.Vmid}/config");
                        
                        var ipConfig = configResponse?.Data?.IpConfig0;
                        if (!string.IsNullOrEmpty(ipConfig) && ipConfig.Contains("ip="))
                        {
                            // format is usually: ip=10.154.0.100/32,gw=10.154.0.1
                            var parts = ipConfig.Split(',');
                            var ipPart = parts.FirstOrDefault(p => p.StartsWith("ip="));
                            if (ipPart != null)
                            {
                                var ipWithPrefix = ipPart.Substring(3); // remove "ip="
                                var ipAddress = ipWithPrefix.Split('/')[0];
                                if (!usedIps.Contains(ipAddress))
                                {
                                    usedIps.Add(ipAddress);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning("Failed to get config for VM {Vmid}: {Error}", vm.Vmid, ex.Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to get used IP addresses from Proxmox: {Error}", ex.Message);
        }

        return usedIps;
    }

    public async Task<bool> ResizeVmAsync(int vmid, int? cores, int? memoryMb, int? diskGb)
    {
        var configParams = new Dictionary<string, string>();
        
        if (cores.HasValue) configParams["cores"] = cores.Value.ToString();
        if (memoryMb.HasValue) configParams["memory"] = memoryMb.Value.ToString();

        if (configParams.Any())
        {
            var response = await _httpClient.PutAsync(
                $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/config",
                new FormUrlEncodedContent(configParams));

            if (!response.IsSuccessStatusCode) return false;
        }

        if (diskGb.HasValue)
        {
            var response = await _httpClient.PutAsync(
                $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/resize",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["disk"] = "scsi0",
                    ["size"] = $"+{diskGb.Value}G"
                }));

            if (!response.IsSuccessStatusCode) return false;
        }

        return true;
    }

    public async Task<int> GetNextAvailableVmidAsync()
    {
        for (int vmid = _settings.VmidRangeStart; vmid <= _settings.VmidRangeEnd; vmid++)
        {
            if (await IsVmidAvailableAsync(vmid))
                return vmid;
        }
        throw new InternalServerErrorAppException(
            $"No available VMID in range {_settings.VmidRangeStart}-{_settings.VmidRangeEnd}"
        );
    }

    public async Task<bool> IsVmidAvailableAsync(int vmid)
    {
        try
        {
            var response = await _httpClient.GetAsync(
                $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/status/current");
            return !response.IsSuccessStatusCode; // 404/500 means available
        }
        catch
        {
            return true; // Error means VM doesn't exist
        }
    }

    private async Task WaitForTaskAsync(string taskId, int timeoutSeconds = 120)
    {
        _logger.LogInformation("Waiting for task {TaskId} to complete", taskId);
        
        var startTime = DateTime.UtcNow;
        while ((DateTime.UtcNow - startTime).TotalSeconds < timeoutSeconds)
        {
            var response = await _httpClient.GetFromJsonAsync<ProxmoxResponse<TaskStatusData>>(
                $"/api2/json/nodes/{_settings.Node}/tasks/{taskId}/status");

            if (response?.Data == null) 
            {
                await Task.Delay(1000);
                continue;
            }

            if (response.Data.Status == "stopped")
            {
                if (response.Data.Exitstatus != "OK")
                    throw new InternalServerErrorAppException($"Task failed: {response.Data.Exitstatus}");
                
                _logger.LogInformation("Task {TaskId} completed successfully", taskId);
                return;
            }

            await Task.Delay(1000);
        }
        throw new TimeoutException($"Task {taskId} did not complete within {timeoutSeconds} seconds");
    }
}

// Response DTOs
public class ProxmoxResponse<T> 
{ 
    [JsonPropertyName("data")]
    public T Data { get; set; } = default!; 
}

public class ProxmoxTaskResponse 
{ 
    [JsonPropertyName("data")]
    public string Data { get; set; } = string.Empty; 
}

public class VmStatusData 
{ 
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    
    [JsonPropertyName("cpu")]
    public double Cpu { get; set; }
    
    [JsonPropertyName("mem")]
    public long Mem { get; set; }
    
    [JsonPropertyName("maxmem")]
    public long Maxmem { get; set; }
    
    [JsonPropertyName("uptime")]
    public long Uptime { get; set; }
}

public class TaskStatusData 
{ 
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    
    [JsonPropertyName("exitstatus")]
    public string Exitstatus { get; set; } = string.Empty;
}

public class AgentResult
{
    [JsonPropertyName("result")]
    public AgentNetworkData[]? Result { get; set; }
}

public class AgentNetworkData
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("ip-addresses")]
    public IpAddressInfo[]? IpAddresses { get; set; }
}

public class IpAddressInfo
{
    [JsonPropertyName("ip-address")]
    public string IpAddress { get; set; } = string.Empty;
    
    [JsonPropertyName("ip-address-type")]
    public string IpAddressType { get; set; } = string.Empty;
}

public class VmListItem
{
    [JsonPropertyName("vmid")]
    public int Vmid { get; set; }
}

public class VmConfig
{
    [JsonPropertyName("ipconfig0")]
    public string IpConfig0 { get; set; } = string.Empty;
}
