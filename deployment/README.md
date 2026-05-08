# Deployment

Paket ini menjalankan full stack `proxmox-pens` dengan `docker compose` menggunakan image aplikasi yang sudah dibuild sebelumnya. Service `frontend` dan `backend` tidak memakai `build:`; Anda perlu mengisi referensi image sendiri lewat file `.env`.

## Isi Yang Disediakan

- `frontend` di port `8000`
- `backend` di port `5144`
- `postgres` untuk database aplikasi
- `minio` untuk object storage
- `minio-init` untuk membuat bucket MinIO otomatis saat startup
- `watchtower` untuk memeriksa image update dan me-restart container aplikasi otomatis

Dependency eksternal berikut tidak dijalankan di compose dan harus diisi lewat environment variable:

- `Proxmox`
- `WireGuard`
- `PostgresManagement`

## Setup

1. Copy template environment:

```bash
cp .env.example .env
```

2. Isi image aplikasi di `.env`:

```dotenv
FRONTEND_IMAGE=your-registry/your-frontend:tag
BACKEND_IMAGE=your-registry/your-backend:tag
```

3. Sesuaikan environment lain yang dibutuhkan:

- `VITE_BACKEND_BASE_URL`
- `WATCHTOWER_POLL_INTERVAL`
- `WATCHTOWER_CLEANUP`
- `POSTGRES_*`
- `MINIO_*`
- `Storage__MinIO__*`
- `ReverseProxy__Enabled`
- `Jwt__*`
- `Cors__AllowedOrigins`
- `Proxmox__*`
- `WireGuard__*`
- `PostgresManagement__*`

## Menjalankan

Jalankan dari folder ini:

```bash
docker compose up -d
```

Untuk melihat hasil render konfigurasi:

```bash
docker compose config
```

Untuk menghentikan stack:

```bash
docker compose down
```

Jika Anda juga ingin menghapus volume lokal dependency:

```bash
docker compose down -v
```

## Urutan Startup

- `postgres` menunggu healthcheck siap
- `minio` menunggu healthcheck siap
- `minio-init` membuat bucket jika belum ada
- `backend` start setelah `postgres`, `minio`, dan `minio-init`
- `frontend` start setelah `backend`
- `watchtower` start setelah `frontend` dan `backend`

## Catatan Penting

- Deployment ini ditujukan untuk environment production-style dengan `ASPNETCORE_ENVIRONMENT=Production`.
- Migrasi database dan seed admin awal tidak dijalankan otomatis oleh compose ini.
- Backend saat ini hanya menjalankan `DbInitializer` pada mode `Development`, jadi akun admin default tidak akan dibuat otomatis di deployment ini.
- Jika `FRONTEND_IMAGE` atau `BACKEND_IMAGE` belum diisi dengan image yang valid, `docker compose up` tidak akan bisa dipakai untuk deployment nyata.
- `watchtower` hanya memantau container yang diberi label `com.centurylinklabs.watchtower.enable=true`, jadi pada konfigurasi ini default-nya hanya `frontend` dan `backend`.
- `watchtower` membutuhkan akses ke `/var/run/docker.sock` untuk menarik image baru dan me-restart container.

## Bootstrap Database Manual

Sebelum aplikasi dipakai, pastikan schema dan data awal sudah disiapkan lewat pipeline atau langkah manual yang sesuai dengan image backend Anda. Jika image backend menyediakan tooling .NET/EF Core, pola umumnya seperti ini:

```bash
docker run --rm --env-file .env YOUR_BACKEND_IMAGE dotnet ef database update
```

Jika image Anda tidak menyertakan `dotnet ef`, lakukan migrasi melalui pipeline CI/CD atau job bootstrap terpisah.

## Environment Yang Perlu Diperhatikan

- `PostgresqlSettings__Host` sengaja diarahkan ke service internal `postgres`
- `Storage__Provider` dipaksa ke `MinIO`
- `Storage__MinIO__EndpointURL` sengaja diarahkan ke `http://minio:9000`
- `ReverseProxy__Enabled=true` dipakai saat backend berjalan di belakang reverse proxy yang terminate TLS
- `PostgresManagement__Host` tetap harus menunjuk ke host eksternal, bukan service compose lokal
- `WATCHTOWER_POLL_INTERVAL` memakai detik; nilai `300` berarti cek update setiap 5 menit
