# Internationalization (i18n)

## Overview

Aplikasi mendukung dua bahasa: **Bahasa Indonesia** (`id`) dan **English** (`en`). Sistem i18n menggunakan `react-intl` dengan file JSON sebagai sumber terjemahan.

---

## File Location

```
i18n/messages/
├── id.json    # Bahasa Indonesia (default)
└── en.json    # English
```

---

## Translation Key Convention

Keys menggunakan **dot-notation** dengan format hierarkis:

```
{MODULE}.{SECTION}.{ACTION/FIELD}
```

Contoh:
- `SERVER.CREATE.TITLE` — Judul modal create server
- `AUTH.LOGIN.SUBMIT` — Tombol submit login
- `DASHBOARD.STAT.TOTAL_SERVERS` — Label statistik total server

---

## Key Categories

### Authentication (`AUTH.*`)

| Key | ID | EN |
|-----|----|----|
| `AUTH.LOGIN.TITLE` | Selamat Datang | Welcome |
| `AUTH.LOGIN.SUBMIT` | Masuk | Sign In |
| `AUTH.REGISTER.TITLE` | Buat Akun | Create Account |
| `AUTH.REGISTER.SUCCESS` | Akun berhasil dibuat! | Account created! |

### Dashboard (`DASHBOARD.*`)

| Key | ID | EN |
|-----|----|----|
| `DASHBOARD.TITLE` | Dashboard | Dashboard |
| `DASHBOARD.STAT.TOTAL_SERVERS` | Total Server | Total Servers |
| `DASHBOARD.STAT.ACTIVE_SERVERS` | Server Aktif | Active Servers |
| `DASHBOARD.STAT.TOTAL_RAM` | Total RAM Dialokasikan | Total RAM Allocated |

### Server Management (`SERVER.*`)

| Key | ID | EN |
|-----|----|----|
| `SERVER.CREATE` | Buat Server | Create Server |
| `SERVER.CREATE.CLOUD_INIT` | Konfigurasi Cloud-Init | Cloud-Init Configuration |
| `SERVER.CREATE.NETWORK_TYPE` | Tipe Jaringan | Network Type |
| `SERVER.CREATE.NETWORK_DHCP` | Otomatis (DHCP) | Automatic (DHCP) |
| `SERVER.CREATE.NETWORK_STATIC` | Manual (Static) | Manual (Static) |
| `SERVER.CREATE.IP_ADDRESS_SELECT` | Pilih IP Address | Select IP Address |
| `SERVER.CREATE.IP_AVAILABLE_HINT` | {available} dari {total} IP tersedia | {available} of {total} IPs available |
| `SERVER.RESET_PASSWORD` | Reset Password | Reset Password |
| `SERVER.RESET_PASSWORD.USERNAME_HINT` | Username yang ingin diubah... | The username whose password... |

### User Management (`USER.*`)

| Key | ID | EN |
|-----|----|----|
| `USER.TITLE` | Manajemen Pengguna | User Management |
| `USER.ADMIN_ACCESS` | Akses Admin | Admin Access |

### Global (`GLOBAL.*`)

| Key | ID | EN |
|-----|----|----|
| `GLOBAL.BUTTON.CREATE` | Buat | Create |
| `GLOBAL.BUTTON.CANCEL` | Batal | Cancel |
| `GLOBAL.BUTTON.SAVE` | Simpan | Save |
| `GLOBAL.BUTTON.LOGOUT` | Keluar | Logout |

---

## Usage in Components

### Basic Translation

```tsx
import { useIntl } from "react-intl";

const { formatMessage } = useIntl();

<h1>{formatMessage({ id: "SERVER.TITLE" })}</h1>
```

### Translation with Variables

```tsx
// Key: "SERVER.CREATE.IP_AVAILABLE_HINT": "{available} dari {total} IP tersedia"

{formatMessage(
  { id: "SERVER.CREATE.IP_AVAILABLE_HINT" },
  { available: networkInfo.availableIps.length, total: totalIps }
)}
```

### Translation with JSX

```tsx
// Key: "SERVER.RESET_PASSWORD.DESC": "Reset password untuk user di dalam VM {name}."

{formatMessage(
  { id: "SERVER.RESET_PASSWORD.DESC" },
  { name: <strong>{props.server.name}</strong> }
)}
```

---

## Adding a New Translation

1. Tambahkan key di **kedua** file (`id.json` dan `en.json`)
2. Gunakan format yang konsisten: `MODULE.SECTION.ACTION`
3. Gunakan `{variable}` untuk placeholder dinamis
4. Pastikan tidak ada key yang duplikat
