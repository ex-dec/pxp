# Repository & API Layer

## Overview

Frontend menggunakan **Repository Pattern** yang dibangun di atas `@sindika/query-toolkit` (wrapper TanStack React Query). Semua interaksi dengan backend API didefinisikan di file repository, memisahkan data access logic dari komponen UI.

---

## Server Repository

### File Location

```
repository/server/serverRepository.ts
```

### Full Implementation

```typescript
export const serverRepository = createRepository()({
  collection: "api/v1/server",
  http: AxiosSingleton.getInstance(),
  extraMethods: ({ http, collection }) => ({
    getList: (_) => http.get(`${collection}`).then((e) => e.data),
    create: ({ body }) => http.post(`${collection}`, { data: body }).then((e) => e.data),
    update: ({ pathParam, body }) => http.put(`${collection}/${pathParam.id}`, { data: body }).then((e) => e.data),
    delete: ({ pathParam }) => http.delete(`${collection}/${pathParam.id}`).then((e) => e.data),
    start: ({ pathParam }) => http.post(`${collection}/${pathParam.id}/start`, {}).then((e) => e.data),
    stop: ({ pathParam }) => http.post(`${collection}/${pathParam.id}/stop`, {}).then((e) => e.data),
    restart: ({ pathParam }) => http.post(`${collection}/${pathParam.id}/restart`, {}).then((e) => e.data),
    resetPassword: ({ pathParam, body }) => http.post(`${collection}/${pathParam.id}/reset-password`, { data: body }).then((e) => e.data),
    getNetworkInfo: () => http.get(`${collection}/network-info`).then((e) => e.data),
  })
});
```

### Method Reference

| Method           | HTTP    | Endpoint                              | Body Required | Description                     |
| ---------------- | ------- | ------------------------------------- | ------------- | ------------------------------- |
| `getList`        | GET     | `/api/v1/server`                      | No            | Daftar semua server user        |
| `create`         | POST    | `/api/v1/server`                      | Yes           | Provisioning VM baru            |
| `update`         | PUT     | `/api/v1/server/{id}`                 | Yes           | Resize VM (CPU/RAM/Disk)        |
| `delete`         | DELETE  | `/api/v1/server/{id}`                 | No            | Hapus server (soft delete)      |
| `start`          | POST    | `/api/v1/server/{id}/start`           | No            | Start VM                        |
| `stop`           | POST    | `/api/v1/server/{id}/stop`            | No            | Stop VM                         |
| `restart`        | POST    | `/api/v1/server/{id}/restart`         | No            | Restart VM                      |
| `resetPassword`  | POST    | `/api/v1/server/{id}/reset-password`  | Yes           | Reset password via Guest Agent  |
| `getNetworkInfo` | GET     | `/api/v1/server/network-info`         | No            | Info IP tersedia + gateway      |

### Request Body Wrapper

Semua POST dan PUT request **harus** dibungkus dengan `{ data: body }` karena backend menggunakan `BaseRequest<T>` wrapper:

```typescript
// ✅ Benar
http.post(`${collection}`, { data: body })

// ❌ Salah — backend akan menolak
http.post(`${collection}`, body)
```

---

## Hooks

Repository digunakan melalui hooks yang disediakan oleh `@sindika/query-toolkit`:

### useOne — Query data (GET)

```typescript
const { data, isLoading } = useOne({
  resource: "server",
  selectMethod: "getNetworkInfo",
  params: {},                          // Required (bahkan jika kosong)
  queryOptions: {
    enabled: networkType === "static"  // Lazy fetch
  }
});
```

### useCreate — Mutasi data (POST/PUT/DELETE)

```typescript
const { mutate, isPending } = useCreate({
  resource: "server",
  selectMethod: "create",
  mutationOptions: {
    onSuccess: () => {
      toast.success("Server berhasil dibuat!");
      invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
    },
    onError: (err) => {
      toast.error(err?.message ?? "Gagal membuat server");
    }
  }
});

// Panggil mutasi
mutate({ pathParam: {}, body: formData });
```

### useInvalidation — Cache Invalidation

```typescript
const invalidation = useInvalidation();

// Setelah create/update/delete, invalidasi cache list
invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
```

---

## Axios Configuration

### AxiosSingleton

Singleton pattern untuk memastikan satu instance Axios digunakan di seluruh aplikasi.

### Request Interceptor

Secara otomatis menambahkan `Authorization: Bearer <token>` header ke setiap request:

```typescript
config.headers.Authorization = `Bearer ${TokenService.getAccessToken()}`;
```

### Response Interceptor

Menangani error response secara global:
- **401 Unauthorized**: Redirect ke halaman login, hapus token
- **Other errors**: Extract error message dari response body

---

## TypeScript Types

### ServerResponse

```typescript
export interface ServerResponse {
  id: string;
  name: string;
  ipAddress: string;
  status: string;
  ram: number;
  cpuCores: number;
  diskSize: number;
  proxmoxVmid: number;
}
```

### NetworkInfoResponse

```typescript
export interface NetworkInfoResponse {
  gateway: string;
  subnetSuffix: string;
  availableIps: string[];
  usedIps: string[];
}
```

### ServerCreateRequest

```typescript
export interface ServerCreateRequest {
  name: string;
  cores: number;
  ram: number;
  disk: number;
  ciUser: string;
  ciPassword?: string;
  networkType: string;
  ipAddress?: string;
  gateway?: string;
}
```
