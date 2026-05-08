# Server Management Module

## Overview

Module `server-management` adalah modul utama yang mengelola seluruh UI untuk manajemen virtual machine. Modul ini terdiri dari **Server List** (tabel dengan action buttons), **Create Server Modal** (form provisioning dengan Cloud-Init), **Update Server Modal** (resize resources), **Delete Server Modal** (konfirmasi penghapusan), dan **Reset Password Modal**.

---

## File Structure

```
modules/server-management/
├── pages/
│   └── ServersPage.tsx              # (main content in CreateServerModal.tsx)
└── partials/
    └── modal/
        ├── CreateServerModal.tsx     # Create form + Server list + ActionDropdown
        ├── UpdateServerModal.tsx     # Edit server resources
        ├── DeleteServerModal.tsx     # Confirm deletion
        └── ResetVmPasswordModal.tsx  # Reset VM password
```

> **Catatan**: `CreateServerModal.tsx` berisi lebih dari sekadar form create — file ini juga berisi komponen `ServersPage` (server list table) dan `ActionDropdown`.

---

## Create Server Modal

### Zod Validation Schema

```typescript
const createServerSchema = z
  .object({
    name: z.string().min(3, "Name must be at least 3 characters"),
    cores: z.number().min(1).max(8),
    ram: z.number().min(512),
    disk: z.number().min(5),
    ciUser: z.string().min(1, "Username is required"),
    ciPassword: z.string().optional(),
    networkType: z.enum(["dhcp", "static"]),
    ipAddress: z.string().optional(),
    gateway: z.string().optional(),
  })
  .refine(
    (data) => {
      if (data.networkType === "static") {
        return !!data.ipAddress && !!data.gateway;
      }
      return true;
    },
    { message: "IP Address and Gateway are required for Static IP", path: ["ipAddress"] }
  );
```

### Form Fields

| Field         | Type        | Validation                  | Description                    |
| ------------- | ----------- | --------------------------- | ------------------------------ |
| `name`        | text        | min 3 chars                 | Nama server                    |
| `cores`       | number      | 1–8                         | CPU cores                      |
| `ram`         | number      | min 512                     | RAM dalam MB                   |
| `disk`        | number      | min 5                       | Disk dalam GB                  |
| `ciUser`      | text        | required                    | Cloud-Init username            |
| `ciPassword`  | password    | optional                    | Cloud-Init password            |
| `networkType` | select      | `dhcp` / `static`           | Tipe jaringan                  |
| `ipAddress`   | select/text | required jika static        | IP Address (dropdown)          |
| `gateway`     | text        | required jika static        | Gateway (auto-filled, readonly)|

### Network Type: Static — Smart IP Picker

Saat user memilih `networkType = "static"`, form akan:

1. **Fetch Network Info**: Memanggil `GET /api/v1/server/network-info` via `useOne`
2. **Auto-fill Gateway**: Field gateway terisi otomatis dari response dan menjadi read-only
3. **IP Dropdown**: Input teks bebas diganti dengan `<select>` yang hanya berisi IP yang tersedia
4. **Availability Hint**: Menampilkan teks informatif: *"X dari Y IP tersedia"*

```typescript
const { data: networkData, isLoading: isNetworkLoading } = useOne({
  resource: "server",
  selectMethod: "getNetworkInfo",
  params: {},
  queryOptions: { enabled: networkType === "static" }
});
```

**Dropdown menampilkan IP dengan subnet suffix**:
```
10.154.0.100/32
10.154.0.101/32
10.154.0.103/32
```
(IP `10.154.0.102` tidak muncul karena sudah terpakai)

---

## Reset VM Password Modal

### Tujuan

Memungkinkan user mereset password OS di VM yang sudah berjalan tanpa perlu rebuild atau reboot. Menggunakan **QEMU Guest Agent** di belakang layar.

### Zod Schema

```typescript
const resetPasswordSchema = z
  .object({
    username: z.string().min(1, "Username is required"),
    newPassword: z.string().min(8, "Password must be at least 8 characters"),
    confirmPassword: z.string().min(1, "Please confirm your password"),
  })
  .refine((data) => data.newPassword === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
  });
```

### Form Fields

| Field             | Type     | Validation     | Description                         |
| ----------------- | -------- | -------------- | ----------------------------------- |
| `username`        | text     | required       | OS username (default: `ubuntu`)     |
| `newPassword`     | password | min 8 chars    | Password baru                       |
| `confirmPassword` | password | must match     | Konfirmasi password                 |

### API Call

```typescript
mutate({
  pathParam: { id: props.server.id },
  body: { username: data.username, newPassword: data.newPassword }
});
```

### Akses dari Server Table

Reset Password diakses melalui **Action Dropdown** di setiap baris server table:

```
⋮ (More)
├── ✏️ Edit (Update Server)
├── 🔑 Reset Password
└── 🗑️ Delete Server
```

---

## Server List Table

Tabel menampilkan semua server milik user (atau semua server untuk admin):

| Column | Deskripsi                          | Responsive     |
| ------ | ---------------------------------- | -------------- |
| Nama   | Nama VM                           | Selalu tampil  |
| Status | Badge berwarna (Running/Stopped)  | Selalu tampil  |
| Specs  | `{cores}C / {ram}MB / {disk}GB`   | Hidden mobile  |
| IP     | IP Address atau `—`               | Hidden mobile  |
| VMID   | Proxmox VMID                      | Hidden mobile  |
| Aksi   | Start/Stop/Restart + ActionDropdown| Selalu tampil  |

### Status Badge Colors

| Status        | Color  |
| ------------- | ------ |
| `Running`     | Green  |
| `Stopped`     | Red    |
| `Provisioning`| Yellow |
| Other         | Gray   |

### Action Buttons (inline)

Tampil langsung di kolom aksi berdasarkan status VM:
- **Running**: 🔴 Stop + 🔄 Restart
- **Stopped**: ▶️ Start

---

## Modal System

### ModalType.ts — Type Registry

```typescript
export interface ModalMap {
  CreateServer: { title?: string };
  UpdateServer: { title?: string; server: { id: string; cores: number; ram: number; diskSize: number } };
  DeleteServer: { title?: string; server: { id: string; name: string } };
  ResetVmPassword: { title?: string; server: { id: string; name: string; defaultUsername?: string } };
}
```

### ModalContainer.tsx — Renderer

Lazy-loads modal berdasarkan `modal.modal` key dari Zustand store:

```typescript
const CreateServerModal = lazy(() => import("@/modules/.../CreateServerModal"));
const UpdateServerModal = lazy(() => import("@/modules/.../UpdateServerModal"));
const DeleteServerModal = lazy(() => import("@/modules/.../DeleteServerModal"));
const ResetVmPasswordModal = lazy(() => import("@/modules/.../ResetVmPasswordModal"));
```

### Opening a Modal

```typescript
const openModal = useAppStore((s) => s.openModal);

openModal("ResetVmPassword", {
  title: formatMessage({ id: "SERVER.RESET_PASSWORD.TITLE" }),
  server: {
    id: server.id,
    name: server.name,
    defaultUsername: "ubuntu"
  }
});
```

---

## ActionDropdown Component

Dropdown menu portalled ke `document.body` untuk menghindari overflow clipping:

```typescript
function ActionDropdown({ onEdit, onDelete, onResetPassword, formatMessage }) {
  // Menggunakan createPortal ke document.body
  // Posisi dihitung berdasarkan button ref coordinates
  return createPortal(
    <div style={{ position: "fixed", top, left }}>
      <button onClick={onEdit}>✏️ Edit</button>
      <button onClick={onResetPassword}>🔑 Reset Password</button>
      <button onClick={onDelete}>🗑️ Delete</button>
    </div>,
    document.body
  );
}
```

**Mengapa Portal?** Dropdown berada di dalam `<TableCell>` yang memiliki `overflow: hidden`. Tanpa portal, dropdown akan terpotong.
