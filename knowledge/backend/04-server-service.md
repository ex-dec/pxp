# Server Service — Business Logic Layer

## Overview

`ServerService` adalah *service layer* utama yang mengorkestrasikan logika bisnis antara *controller*, *repository*, dan *ProxmoxService*. Service ini menangani ownership validation, lifecycle management, dan menjembatani data Proxmox dengan entitas database.

### File Location

```
Application/Services/ServerService.cs
Application/Interfaces/Services/IServerService.cs
```

---

## Dependencies

```csharp
public ServerService(
    IServerRepository serverRepository,   // Data access
    IProxmoxService proxmoxService,       // Proxmox VE API
    ILogger<ServerService> logger,         // Structured logging
    IServiceScopeFactory scopeFactory,     // Background task DI scope
    IOptions<ProxmoxSettings> options      // Network config (appsettings)
)
```

---

## Interface Contract

```csharp
public interface IServerService
{
    // CRUD
    Task<List<PveServer>> GetServersAsync(string userId, bool isAdmin);
    Task<PveServer?> GetServerAsync(Guid id, string userId, bool isAdmin);
    Task<PveServer> CreateServerAsync(ServerCreateParam param);
    Task<PveServer?> UpdateServerAsync(Guid id, ServerUpdateParam param, bool isAdmin);

    // Lifecycle
    Task<ServerActionResult> StartServerAsync(Guid id, string userId, bool isAdmin);
    Task<ServerActionResult> StopServerAsync(Guid id, string userId, bool isAdmin);
    Task<ServerActionResult> RestartServerAsync(Guid id, string userId, bool isAdmin);
    Task<ServerActionResult> DeleteServerAsync(Guid id, string userId, bool isAdmin);

    // Status
    Task<VmStatus?> GetServerStatusAsync(Guid id, string userId, bool isAdmin);

    // Password Management
    Task<ServerActionResult> ResetVmPasswordAsync(Guid id, string userId, bool isAdmin, string username, string password);

    // Network
    Task<NetworkInfoResponse> GetNetworkInfoAsync();
}
```

---

## Method Documentation

### CreateServerAsync

**Tujuan**: Provisioning VM baru dari template Proxmox.

**Alur**:
```
1. Clone template via ProxmoxService
2. Konfigurasi VM (CPU, RAM, disk, Cloud-Init)
3. Start VM
4. Simpan ke database dengan status "Running"
5. Mulai background IP sync (StartIpAddressSync)
```

**Input** (`ServerCreateParam`):
```csharp
public class ServerCreateParam
{
    public string Name { get; set; }
    public int Cores { get; set; }
    public int Ram { get; set; }
    public int Disk { get; set; }
    public string UserId { get; set; }
    public string CiUser { get; set; } = "ubuntu";
    public string? CiPassword { get; set; }
    public string NetworkType { get; set; } = "dhcp";
    public string? IpAddress { get; set; }
    public string? Gateway { get; set; }
}
```

**Catatan untuk Static IP**: Jika `NetworkType == "static"`, IP address langsung disimpan ke database (tanpa menunggu background sync), karena kita sudah tahu IP-nya dari awal.

---

### DeleteServerAsync

**Tujuan**: Menghapus server (soft delete di database + hard delete di Proxmox).

**Alur**:
```
1. Validasi ownership
2. Hapus VM di Proxmox (stop → wait 3s → delete)
3. Set IsActive = false di database
4. Isi DeletedDate dan DeletedBy
```

---

### ResetVmPasswordAsync

**Tujuan**: Mereset password OS user di VM yang sudah berjalan, tanpa rebuild.

**Alur**:
```
1. Validasi ownership (RequireOwnedServerAsync)
2. Panggil ProxmoxService.SetVmPasswordAsync (QEMU Guest Agent)
3. Return success / throw exception jika gagal
```

**Error**: Jika gagal, throw `BadRequestAppException` dengan pesan bahwa QEMU Guest Agent mungkin tidak aktif.

---

### GetNetworkInfoAsync

**Tujuan**: Menghasilkan informasi jaringan dan daftar IP yang tersedia untuk provisioning Static IP.

**Alur**:
```
1. Ambil konfigurasi dari ProxmoxSettings (Gateway, SubnetSuffix, IP Range)
2. Generate semua IP dalam range (e.g., 10.154.0.100 – 10.154.0.200)
3. Query Proxmox API untuk daftar IP yang sudah terpakai
4. Hitung IP yang tersedia = allIps - usedIps
```

**Response** (`NetworkInfoResponse`):
```csharp
public class NetworkInfoResponse
{
    public string Gateway { get; set; }           // "10.154.0.1"
    public string SubnetSuffix { get; set; }      // "/32"
    public List<string> AvailableIps { get; set; } // ["10.154.0.100", ...]
    public List<string> UsedIps { get; set; }      // ["10.154.0.105", ...]
}
```

---

## Background IP Sync (StartIpAddressSync)

Setelah VM di-provisioning, IP address mungkin belum langsung tersedia (terutama untuk DHCP). Background task ini melakukan polling secara berkala:

```
Retry: 30 kali × 10 detik = maksimum 5 menit
```

**Alur**:
1. Membuat DI scope baru (karena berjalan di background thread)
2. Setiap 10 detik, memanggil `GetVmIpAddressAsync(vmid)`
3. Jika IP berhasil didapat, update database dan keluar dari loop
4. Jika gagal setelah 30 kali percobaan, berhenti (IP tetap kosong)

**Mengapa perlu scope baru?** Background task berjalan di luar HTTP request pipeline, sehingga tidak bisa menggunakan scoped services dari request yang membuat task tersebut.

---

## Access Control — RequireOwnedServerAsync

Helper method yang digunakan oleh semua endpoint yang memerlukan akses ke server tertentu:

```csharp
private async Task<PveServer> RequireOwnedServerAsync(Guid id, string userId, bool isAdmin)
{
    var server = await _serverRepository.GetActiveByIdAsync(id);
    if (server == null)
        throw new NotFoundAppException("Server not found");

    if (!CanAccess(server, userId, isAdmin))
        throw new ForbiddenAppException("You do not have access to this server");

    return server;
}

private static bool CanAccess(PveServer? server, string userId, bool isAdmin)
{
    return server != null && (isAdmin || server.OwnerId == userId);
}
```

**Rules**:
- Admin: dapat mengakses semua server
- User biasa: hanya server miliknya sendiri (`OwnerId == userId`)
- Server yang sudah soft-deleted (`IsActive == false`) tidak ditemukan oleh `GetActiveByIdAsync`
