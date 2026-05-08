# Domain Layer — Entities

## PveServer Entity

`PveServer` adalah entitas utama yang merepresentasikan sebuah Virtual Machine (VM) yang dikelola oleh aplikasi. Entitas ini di-mapping ke tabel `dbs000_pveserver` di PostgreSQL.

### File Location

```
Domain/Entities/PveServer.cs
```

### Schema

| Column                    | Type            | C# Type           | Description                                    |
| ------------------------- | --------------- | ----------------- | ---------------------------------------------- |
| `pveserver_id`            | UUID            | `Guid`            | Primary key, auto-generated (UUID v7)          |
| `pveserver_name`          | VARCHAR(255)    | `string`          | Nama VM yang ditampilkan                       |
| `pveserver_code`          | VARCHAR(255)    | `string`          | Kode unik internal (auto-generated)            |
| `pveserver_ipaddress`     | VARCHAR(64)     | `string`          | IP address VM (diisi via background sync)      |
| `pveserver_status`        | VARCHAR(50)     | `string`          | Status VM: `Provisioning`, `Running`, `Stopped`, `Error` |
| `pveserver_ownerid`       | VARCHAR(450)    | `string`          | FK ke `AspNetUsers.Id` — pemilik VM            |
| `pveserver_ram`           | INT             | `int`             | Alokasi RAM dalam MB                           |
| `pveserver_cpucores`      | INT             | `int`             | Jumlah CPU core                                |
| `pveserver_disksize`      | INT             | `int`             | Ukuran disk dalam GB                           |
| `pveserver_proxmoxvmid`   | INT             | `int`             | VMID di Proxmox VE cluster                     |
| `pveserver_isactive`      | BOOL            | `bool`            | Soft-delete flag (`true` = aktif)              |
| `pveserver_createddate`   | TIMESTAMPTZ     | `DateTimeOffset`  | Tanggal pembuatan                              |
| `pveserver_updateddate`   | TIMESTAMPTZ     | `DateTimeOffset?` | Tanggal terakhir diperbarui                    |
| `pveserver_deleteddate`   | TIMESTAMPTZ     | `DateTimeOffset?` | Tanggal dihapus (soft delete)                  |
| `pveserver_createdby`     | VARCHAR(255)    | `string?`         | User ID pembuat                                |
| `pveserver_updatedby`     | VARCHAR(255)    | `string?`         | User ID yang terakhir mengubah                 |
| `pveserver_deletedby`     | VARCHAR(255)    | `string?`         | User ID yang menghapus                         |

### Relationships

- **AppUser (Owner)**: `PveServer.OwnerId` → `AppUser.Id` (Many-to-One). Setiap server dimiliki oleh seorang user.

### Code

```csharp
[Table("dbs000_pveserver")]
public class PveServer
{
    [Key]
    [Column("pveserver_id")]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("pveserver_name")]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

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

    // Audit fields...
}
```

### Soft Delete Behavior

Saat user menghapus server:
1. `IsActive` di-set ke `false`
2. `DeletedDate` diisi dengan `DateTimeOffset.UtcNow`
3. `DeletedBy` diisi dengan `userId`
4. VM dihapus dari Proxmox VE (hard delete di sisi Proxmox)
5. Data server tetap ada di database untuk audit trail

Query repository hanya mengembalikan server dengan `IsActive == true`, sehingga server yang dihapus tidak muncul di daftar.

---

## AppUser Entity

`AppUser` merupakan ekstensi dari `IdentityUser` bawaan ASP.NET Core Identity. Saat ini tidak memiliki properti tambahan selain yang disediakan oleh Identity.

### Properti Bawaan Identity

| Property       | Type   | Description              |
| -------------- | ------ | ------------------------ |
| `Id`           | string | Primary key (GUID)       |
| `Email`        | string | Email address            |
| `UserName`     | string | Username                 |
| `PasswordHash` | string | Hashed password          |

### Roles

Aplikasi menggunakan dua role utama:
- **Admin**: Full access ke semua resource (servers, users)
- **User**: Hanya dapat mengelola server miliknya sendiri

Role di-manage melalui tabel `AspNetUserRoles` (many-to-many antara user dan role).
