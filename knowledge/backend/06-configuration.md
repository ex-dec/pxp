# Configuration — appsettings.json

## Overview

Semua konfigurasi aplikasi terpusat di `appsettings.json`. Dokumen ini menjelaskan setiap section dan property-nya secara detail.

### File Location

```
appsettings.json
```

---

## Full Configuration Reference

```json
{
  "PostgresqlSettings": {
    "Host": "localhost",
    "Port": "5432",
    "Database": "proxmox",
    "Username": "hduser",
    "Password": "jarkom@123",
    "SSLMode": "Prefer",
    "MaxPoolSize": "20",
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  },
  "Proxmox": {
    "Host": "https://cluster.pve-it.sindika.co.id",
    "Node": "node1",
    "TokenId": "root@pam!test",
    "TokenSecret": "857ddb50-2d8e-4787-82bd-d455b7bbbb64",
    "TemplateVmid": 105,
    "StoragePool": "local-lvm",
    "NetworkBridge": "local",
    "NetworkGateway": "10.154.0.1",
    "NetworkSubnetSuffix": "/32",
    "NetworkIpRangeStart": "10.154.0.100",
    "NetworkIpRangeEnd": "10.154.0.200",
    "VmidRangeStart": 1000,
    "VmidRangeEnd": 9999,
    "UseCloudInit": true
  },
  "Jwt": {
    "Secret": "...",
    "Issuer": "ProxmoxProvisioner",
    "Audience": "ProxmoxProvisionerUsers",
    "ExpirationMinutes": 60
  }
}
```

---

## Section: PostgresqlSettings

| Key                          | Description                               | Example        |
| ---------------------------- | ----------------------------------------- | -------------- |
| `Host`                       | PostgreSQL hostname                       | `localhost`    |
| `Port`                       | PostgreSQL port                           | `"5432"`       |
| `Database`                   | Nama database aplikasi                    | `proxmox`      |
| `Username`                   | Username koneksi aplikasi                 | `hduser`       |
| `Password`                   | Password koneksi aplikasi                 | `••••••`       |
| `SSLMode`                    | Mode SSL untuk koneksi PostgreSQL         | `Prefer`       |
| `MaxPoolSize`                | Maksimum koneksi di pool                  | `"20"`         |
| `SecretManager:Provider`     | Provider secret manager opsional          | `""`           |
| `SecretManager:SecretName`   | Nama secret untuk resolusi credential     | `""`           |

`ApplicationDbContext` mengambil connection string melalui `PostgresqlConnectionManager` dari `Sindika.AspNet.Connection`, bukan dari `ConnectionStrings:DefaultConnection`.

---

## Section: Proxmox

Settings di-mapping ke class `ProxmoxSettings` via `IOptions<ProxmoxSettings>`.

### Koneksi & Autentikasi

| Key           | Type   | Default | Description                                           |
| ------------- | ------ | ------- | ----------------------------------------------------- |
| `Host`        | string | —       | Base URL Proxmox VE cluster (termasuk `https://`)     |
| `Node`        | string | `"pve"` | Nama node Proxmox yang digunakan                      |
| `TokenId`     | string | —       | API Token ID (`user@realm!tokenname`)                 |
| `TokenSecret` | string | —       | API Token Secret (UUID)                               |

### VM Provisioning

| Key             | Type | Default      | Description                                         |
| --------------- | ---- | ------------ | --------------------------------------------------- |
| `TemplateVmid`  | int  | `105`        | VMID template yang akan di-clone                    |
| `StoragePool`   | str  | `"local-lvm"`| Storage pool untuk disk VM                          |
| `UseCloudInit`  | bool | `true`       | Aktifkan konfigurasi Cloud-Init saat provisioning   |
| `VmidRangeStart`| int  | `1000`       | Batas bawah VMID untuk VM yang dibuat               |
| `VmidRangeEnd`  | int  | `9999`       | Batas atas VMID                                     |

### Network Configuration

| Key                   | Type   | Default | Description                                       |
| --------------------- | ------ | ------- | ------------------------------------------------- |
| `NetworkBridge`       | string | `"vmbr0"` | Nama bridge yang digunakan untuk network adapter |
| `NetworkGateway`      | string | —       | Gateway default untuk Static IP provisioning      |
| `NetworkSubnetSuffix` | string | `"/32"` | Subnet suffix yang di-append ke IP address        |
| `NetworkIpRangeStart` | string | —       | IP pertama dalam range yang dialokasikan          |
| `NetworkIpRangeEnd`   | string | —       | IP terakhir dalam range yang dialokasikan         |

**Contoh**: Dengan `NetworkIpRangeStart = "10.154.0.100"` dan `NetworkIpRangeEnd = "10.154.0.200"`, aplikasi akan mengelola 101 IP address (100–200 inklusif).

---

## Section: Jwt

| Key                 | Type   | Description                         |
| ------------------- | ------ | ----------------------------------- |
| `Secret`            | string | HMAC-SHA256 signing key (≥32 chars) |
| `Issuer`            | string | Token issuer claim                  |
| `Audience`          | string | Token audience claim                |
| `ExpirationMinutes` | int    | Token lifetime in minutes           |

---

## ProxmoxSettings C# Class

```csharp
public class ProxmoxSettings
{
    public string Host { get; set; } = string.Empty;
    public string Node { get; set; } = "pve";
    public string TokenId { get; set; } = string.Empty;
    public string TokenSecret { get; set; } = string.Empty;
    public int TemplateVmid { get; set; } = 105;
    public string StoragePool { get; set; } = "local-lvm";
    public string NetworkBridge { get; set; } = "vmbr0";
    public string NetworkGateway { get; set; } = string.Empty;
    public string NetworkSubnetSuffix { get; set; } = "/32";
    public string NetworkIpRangeStart { get; set; } = string.Empty;
    public string NetworkIpRangeEnd { get; set; } = string.Empty;
    public int VmidRangeStart { get; set; } = 1000;
    public int VmidRangeEnd { get; set; } = 9999;
    public bool UseCloudInit { get; set; } = true;
}
```

### Registration di Program.cs

```csharp
builder.Services.Configure<ProxmoxSettings>(builder.Configuration.GetSection("Proxmox"));
```

Digunakan via DI:
```csharp
public ProxmoxService(HttpClient httpClient, IOptions<ProxmoxSettings> settings, ...)
{
    _settings = settings.Value;
}
```
