# Proxmox Service — Proxmox VE API Integration

## Overview

`ProxmoxService` adalah *service layer* yang mengenkapsulasi semua interaksi dengan **Proxmox VE REST API**. Service ini bertanggung jawab untuk VM lifecycle management, konfigurasi Cloud-Init, password management via QEMU Guest Agent, dan network discovery.

### File Location

```
Application/Services/ProxmoxService.cs
Application/Interfaces/Services/IProxmoxService.cs
```

---

## Authentication

Proxmox VE API menggunakan **PVE API Token** untuk autentikasi. Token dikonfigurasi di `appsettings.json` dan di-set sebagai `Authorization` header pada setiap request.

```csharp
_httpClient.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("PVEAPIToken", 
        $"{_settings.TokenId}={_settings.TokenSecret}");
```

Format header: `Authorization: PVEAPIToken root@pam!test=857ddb50-...`

---

## Interface Contract

```csharp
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
```

---

## Method Documentation

### CloneTemplateAsync

**Tujuan**: Membuat VM baru dengan meng-clone template yang sudah ada.

**Alur Proses**:
1. Mencari VMID yang tersedia berikutnya (range: `VmidRangeStart` – `VmidRangeEnd`)
2. Clone template → `POST /nodes/{node}/qemu/{templateVmid}/clone`
3. Tunggu task clone selesai via polling
4. Konfigurasi VM (CPU, RAM, network, Cloud-Init) → `PUT /nodes/{node}/qemu/{vmid}/config`
5. Resize disk jika diperlukan → `PUT /nodes/{node}/qemu/{vmid}/resize`
6. Start VM → `POST /nodes/{node}/qemu/{vmid}/status/start`

**Cloud-Init Options**:

```csharp
public class CloudInitOptions
{
    public string CiUser { get; set; } = "ubuntu";
    public string? CiPassword { get; set; }
    public string NetworkType { get; set; } = "dhcp";   // "dhcp" | "static"
    public string? IpAddress { get; set; }               // e.g., "10.154.0.100/32"
    public string? Gateway { get; set; }                 // e.g., "10.154.0.1"
}
```

**Konfigurasi yang dikirim ke Proxmox**:

| Parameter   | Contoh Nilai                          | Keterangan                   |
| ----------- | ------------------------------------- | ---------------------------- |
| `cores`     | `2`                                   | Jumlah CPU core              |
| `memory`    | `2048`                                | RAM dalam MB                 |
| `net0`      | `virtio,bridge=local`                 | Network adapter              |
| `ipconfig0` | `ip=10.154.0.100/32,gw=10.154.0.1`   | Static IP (Cloud-Init)       |
| `ipconfig0` | `ip=dhcp`                             | DHCP (Cloud-Init)            |
| `ciuser`    | `ubuntu`                              | Cloud-Init username          |
| `cipassword`| `secretpassword`                      | Cloud-Init password          |

---

### SetVmPasswordAsync

**Tujuan**: Mereset password user di dalam VM yang sudah berjalan tanpa perlu reboot atau rebuild.

**Mekanisme**: Menggunakan **QEMU Guest Agent** yang harus sudah terinstall dan aktif di dalam VM.

**Proxmox API**: `POST /nodes/{node}/qemu/{vmid}/agent/set-user-password`

```csharp
var response = await _httpClient.PostAsync(
    $"/api2/json/nodes/{_settings.Node}/qemu/{vmid}/agent/set-user-password",
    new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["username"] = username,
        ["password"] = password
    }));
```

**Prasyarat**:
- VM harus dalam status **Running**
- Package `qemu-guest-agent` harus terinstall di dalam VM
- Service `qemu-guest-agent` harus aktif (`systemctl status qemu-guest-agent`)

**Catatan Penting**: Fitur ini hanya mengubah password, bukan membuat user baru. User yang ditargetkan harus sudah ada di dalam OS.

---

### GetVmIpAddressAsync

**Tujuan**: Mengambil IP address dari VM yang sedang berjalan via QEMU Guest Agent.

**Proxmox API**: `GET /nodes/{node}/qemu/{vmid}/agent/network-get-interfaces`

**Response Structure**:
```json
{
  "data": {
    "result": [
      {
        "name": "eth0",
        "ip-addresses": [
          {
            "ip-address": "10.154.0.100",
            "ip-address-type": "ipv4",
            "prefix": 32
          }
        ]
      }
    ]
  }
}
```

**Logic**:
- Skip interface `lo` (loopback)
- Skip IP yang dimulai dengan `127.`
- Ambil IPv4 pertama yang ditemukan

**Custom DTOs** (untuk deserialisasi response):
```csharp
public class AgentResult
{
    [JsonPropertyName("result")]
    public AgentNetworkData[] Result { get; set; }
}

public class AgentNetworkData
{
    [JsonPropertyName("name")]
    public string Name { get; set; }
    
    [JsonPropertyName("ip-addresses")]
    public AgentIpAddress[] IpAddresses { get; set; }
}
```

> **Catatan**: Response Proxmox Agent memiliki wrapper `data.result` (bukan `data` langsung ke array), sehingga diperlukan DTO `AgentResult` sebagai perantara.

---

### GetUsedIpAddressesAsync

**Tujuan**: Mengambil semua IP address yang sudah digunakan oleh VM di Proxmox cluster. Digunakan untuk fitur Network Info / IP Picker.

**Alur**:
1. `GET /nodes/{node}/qemu` → Daftar semua VM (termasuk yang dibuat di luar aplikasi)
2. Untuk setiap VM: `GET /nodes/{node}/qemu/{vmid}/config` → Ambil field `ipconfig0`
3. Parse format `ip=10.154.0.100/32,gw=10.154.0.1` → Ekstrak IP address

**Mengapa Proxmox sebagai Source of Truth?**
- Tidak semua VM dikelola oleh aplikasi ini
- VM yang dibuat langsung via Proxmox UI juga harus terdeteksi
- VM yang dihapus (baik via app maupun Proxmox) otomatis membebaskan IP-nya

---

### ResizeVmAsync

**Tujuan**: Mengubah resource (CPU, RAM, disk) dari VM yang sudah ada.

**Proxmox API**:
- Config (CPU/RAM): `PUT /nodes/{node}/qemu/{vmid}/config`
- Disk Resize: `PUT /nodes/{node}/qemu/{vmid}/resize`

**Catatan**: Disk hanya bisa **ditambah** ukurannya (`+{size}G`), tidak bisa dikurangi.

---

## Data Transfer Objects

### VmStatus

```csharp
public class VmStatus
{
    public string Status { get; set; }    // "running", "stopped", "paused"
    public double CpuUsage { get; set; }
    public long MemoryUsed { get; set; }
    public long MemoryMax { get; set; }
    public long Uptime { get; set; }
}
```

### VmListItem & VmConfig (untuk GetUsedIpAddressesAsync)

```csharp
public class VmListItem
{
    [JsonPropertyName("vmid")]
    public int Vmid { get; set; }
}

public class VmConfig
{
    [JsonPropertyName("ipconfig0")]
    public string IpConfig0 { get; set; }
}
```
