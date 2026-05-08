# API Endpoints — ServersController

## Overview

`ServersController` menyediakan REST API untuk manajemen VM. Semua endpoint memerlukan JWT authentication dan menggunakan *Sindika RBAC attributes* (`[Page]`, `[Event]`) untuk otorisasi berbasis role.

### File Location

```
API/Controllers/ServersController.cs
```

### Base Route

```
/api/v1/server
```

### Attributes

```csharp
[ApiController]
[Route("api/v1/server")]
[Authorize]                         // Semua endpoint butuh JWT
[Page("server", "Server Management")]  // RBAC page identifier
[PrivateScope]                       // Requires authenticated scope
```

---

## Endpoint Reference

### GET /api/v1/server — List All Servers

**Event**: `view`

**Access Control**: Admin melihat semua server. User biasa hanya melihat server miliknya.

**Response**:
```json
{
  "status": "success",
  "message": "Get servers successfully",
  "data": [
    {
      "id": "019727f1-...",
      "name": "web-server-01",
      "ipAddress": "10.154.0.100",
      "status": "Running",
      "ram": 2048,
      "cpuCores": 2,
      "diskSize": 20,
      "proxmoxVmid": 1000
    }
  ]
}
```

---

### GET /api/v1/server/{id} — Get Server by ID

**Event**: `view`

**Path Parameters**: `id` (GUID)

**Error Responses**:
- `404 Not Found` — Server tidak ditemukan atau sudah dihapus
- `403 Forbidden` — User bukan pemilik server

---

### POST /api/v1/server — Create Server (Provisioning)

**Event**: `upsert`

**Request Body**:
```json
{
  "data": {
    "name": "web-server-01",
    "cores": 2,
    "ram": 2048,
    "disk": 20,
    "ciUser": "ubuntu",
    "ciPassword": "secretpassword",
    "networkType": "static",
    "ipAddress": "10.154.0.100/32",
    "gateway": "10.154.0.1"
  }
}
```

| Field         | Type   | Required | Description                                  |
| ------------- | ------ | -------- | -------------------------------------------- |
| `name`        | string | ✅       | Nama server (min 3 chars)                    |
| `cores`       | int    | ✅       | Jumlah CPU core (1-8)                        |
| `ram`         | int    | ✅       | RAM dalam MB (min 512)                       |
| `disk`        | int    | ✅       | Disk dalam GB (min 5)                        |
| `ciUser`      | string | ✅       | Cloud-Init OS username                       |
| `ciPassword`  | string | ❌       | Cloud-Init password (opsional)               |
| `networkType` | string | ✅       | `"dhcp"` atau `"static"`                     |
| `ipAddress`   | string | ❌*      | IP dalam format CIDR (`10.154.0.100/32`)     |
| `gateway`     | string | ❌*      | Gateway IP (`10.154.0.1`)                    |

> *Required jika `networkType == "static"`

**Response**: `201 Created` dengan data server yang baru dibuat.

**Process**: Clone template → Configure → Start → Save to DB → Background IP sync

---

### POST /api/v1/server/{id}/start — Start Server

**Event**: `upsert`

**Process**: Memanggil Proxmox Start API → Update status DB ke `"Running"`

---

### POST /api/v1/server/{id}/stop — Stop Server

**Event**: `upsert`

**Process**: Memanggil Proxmox Stop API → Update status DB ke `"Stopped"`

---

### POST /api/v1/server/{id}/restart — Restart Server

**Event**: `upsert`

**Process**: Stop → Wait 2s → Start → Update status DB ke `"Running"`

---

### DELETE /api/v1/server/{id} — Delete Server

**Event**: `delete`

**Process**: Stop VM → Wait 3s → Delete di Proxmox → Soft delete di DB (`IsActive = false`)

---

### GET /api/v1/server/{id}/status — Get VM Status

**Event**: `view`

**Response**:
```json
{
  "data": {
    "status": "running",
    "cpuUsage": 0.12,
    "memoryUsed": 536870912,
    "memoryMax": 2147483648,
    "uptime": 86400
  }
}
```

---

### PUT /api/v1/server/{id} — Update Server (Resize)

**Event**: `upsert`

**Request Body**:
```json
{
  "data": {
    "cores": 4,
    "ram": 4096,
    "disk": 10
  }
}
```

> **Catatan**: Semua field bersifat opsional. Hanya field yang disertakan yang akan diubah. Disk hanya bisa ditambah, tidak bisa dikurangi.

---

### POST /api/v1/server/{id}/reset-password — Reset VM Password

**Event**: `upsert`

**Request Body**:
```json
{
  "data": {
    "username": "ubuntu",
    "newPassword": "newSecurePassword123"
  }
}
```

| Field         | Type   | Required | Description                        |
| ------------- | ------ | -------- | ---------------------------------- |
| `username`    | string | ✅       | OS username yang passwordnya diubah |
| `newPassword` | string | ✅       | Password baru                      |

**Prasyarat**: VM harus running + QEMU Guest Agent aktif.

**Error**: `400 Bad Request` jika Guest Agent tidak merespons.

---

### GET /api/v1/server/network-info — Get Available IPs

**Event**: `view`

**Response**:
```json
{
  "data": {
    "gateway": "10.154.0.1",
    "subnetSuffix": "/32",
    "availableIps": ["10.154.0.100", "10.154.0.101", "10.154.0.103"],
    "usedIps": ["10.154.0.102", "10.154.0.105"]
  }
}
```

**Logic**: Generate semua IP dalam range yang dikonfigurasi (`appsettings.json`), kurangi dengan IP yang terpakai di Proxmox cluster.

---

## Request Wrapper Pattern

Semua POST/PUT endpoint menggunakan `BaseRequest<T>` wrapper dari Sindika library:

```json
{
  "data": { ... }   // Actual payload
}
```

Hal ini menjadi penting karena frontend harus membungkus body dengan `{ data: payload }`.

---

## Response Wrapper Pattern

Semua response menggunakan `ResponseHelper.Success()`:

```json
{
  "status": "success",
  "message": "...",
  "data": { ... }
}
```
