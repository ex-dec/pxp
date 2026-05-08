# Frontend Architecture Overview

## Introduction

Proxmox Provisioner Frontend adalah **Single Page Application (SPA)** yang dibangun dengan **React 19**, **TypeScript**, dan **Vite**. Frontend ini menyediakan antarmuka modern untuk mengelola virtual machine di Proxmox VE cluster, termasuk provisioning, lifecycle management, dan password reset.

---

## Technology Stack

| Technology           | Version | Purpose                                     |
| -------------------- | ------- | ------------------------------------------- |
| React                | 19.x   | UI library                                  |
| TypeScript           | 5.9.x  | Type-safe JavaScript                        |
| Vite                 | 7.x    | Build tool and dev server                   |
| TailwindCSS          | 3.4.x  | Utility-first CSS framework                 |
| React Router         | 7.x    | Client-side routing                         |
| TanStack React Query | 5.x    | Server state management (via @sindika/query-toolkit) |
| Zustand              | 5.x    | Client state management                     |
| React Hook Form      | 7.x    | Form handling                               |
| Zod                  | 4.x    | Schema validation                           |
| shadcn/ui            | —      | UI component library (Radix-based)          |
| Framer Motion        | 12.x   | Animations                                  |
| Sonner               | 2.x    | Toast notifications                         |
| Lucide React         | —      | Icon library                                |
| react-intl           | —      | Internationalization (i18n)                 |

### Internal Libraries

| Library                  | Purpose                                           |
| ------------------------ | ------------------------------------------------- |
| `@sindika/query-toolkit` | Repository pattern + hooks for TanStack Query     |
| `@sindika/validation`    | Zod-based validation with react-hook-form support |

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         main.tsx                                │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │                    Providers Layer                       │   │
│  │  ThemeProvider → QueryClientProvider → TranslationProvider│  │
│  │  → BreadcrumbProvider → NuqsAdapter → RouterProvider     │   │
│  └─────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                      Routing Layer                              │
│  AppRouting → AppProtectedRoutes → Module Routes                │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                       Module Layer                              │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐         │
│  │  Dashboard    │  │   Servers    │  │   Users      │         │
│  │  (stats)      │  │  (CRUD+VM)   │  │  (admin)     │         │
│  └──────────────┘  └──────────────┘  └──────────────┘         │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Data Layer                                   │
│  Repository (serverRepository) → API (AxiosSingleton)           │
│  → Hooks (useCreate, useOne, useList)                           │
└─────────────────────────────────────────────────────────────────┘
```

---

## Project Structure

```
frontend/src/
├── api/                           # HTTP client & interceptors
│   ├── axios/
│   │   └── AxiosSingleton.ts      # Axios instance (singleton)
│   ├── interceptors/
│   │   ├── requestInterceptor.ts  # JWT token injection
│   │   └── responseInterceptor.ts # Error handling, 401 redirect
│   └── services/
│       └── TokenService.ts        # JWT token storage (localStorage)
│
├── components/                    # Shared components
│   ├── modal/
│   │   ├── ModalContainer.tsx     # Central modal renderer
│   │   └── ModalType.ts          # Type-safe modal registry
│   └── ui/                       # shadcn/ui components
│       ├── button.tsx
│       ├── input.tsx
│       ├── dialog.tsx
│       ├── badge.tsx
│       ├── card.tsx
│       ├── label.tsx
│       └── table.tsx
│
├── hooks/                         # Custom React hooks
│   └── useQueryToolkit.ts         # Wrappers for @sindika/query-toolkit
│
├── i18n/                          # Internationalization
│   └── messages/
│       ├── id.json                # Bahasa Indonesia
│       └── en.json                # English
│
├── modules/                       # Feature modules
│   ├── auth/
│   │   └── pages/
│   │       ├── LoginPage.tsx
│   │       └── RegisterPage.tsx
│   ├── dashboard/
│   │   └── pages/
│   │       └── DashboardPage.tsx
│   ├── server-management/
│   │   ├── pages/
│   │   │   └── ServersPage.tsx    # (embedded in CreateServerModal.tsx)
│   │   └── partials/
│   │       └── modal/
│   │           ├── CreateServerModal.tsx    # Create + Server list (combined)
│   │           ├── UpdateServerModal.tsx    # Edit server resources
│   │           ├── DeleteServerModal.tsx    # Confirm delete
│   │           └── ResetVmPasswordModal.tsx # Reset VM password
│   └── user-management/
│       └── pages/
│           └── UsersPage.tsx
│
├── provider/                      # React providers
│   └── TranslationProvider.tsx
│
├── repository/                    # Data access layer
│   └── server/
│       └── serverRepository.ts    # Server API methods
│
├── stores/                        # Zustand stores
│   ├── AppStore.ts                # Global app state (modal, auth)
│   └── ModalStores.ts            # Modal state management
│
├── types/                         # TypeScript type definitions
│   ├── auth/
│   │   └── LoginResponse.ts
│   └── server/
│       ├── ServerResponse.ts
│       ├── ServerCreateRequest.ts
│       ├── ServerUpdateRequest.ts
│       └── NetworkInfoResponse.ts
│
├── constants/                     # Application constants
│   ├── AppConstants.ts
│   └── RouteConstants.ts
│
└── layouts/                       # Page layouts
    ├── AuthLayout.tsx
    └── DashboardLayout.tsx
```

---

## Key Design Decisions

1. **Modular Architecture**: Fitur diorganisir per-module (`auth`, `dashboard`, `server-management`, `user-management`), masing-masing dengan `pages/` dan `partials/` sendiri.

2. **Repository Pattern**: Semua API call didefinisikan di `serverRepository.ts` menggunakan `createRepository()` dari `@sindika/query-toolkit`, memisahkan data access dari UI logic.

3. **Type-Safe Modals**: Modal system menggunakan `ModalMap` registry (`ModalType.ts`) yang memastikan setiap modal memiliki props yang benar secara TypeScript.

4. **Lazy Loading**: Modal components di-lazy-load via `React.lazy()` untuk optimasi bundle size.

5. **Internationalization**: Semua teks UI menggunakan translation keys (`react-intl`), mendukung bahasa Indonesia dan English.

6. **Request Wrapper**: Semua POST/PUT request dibungkus dengan `{ data: payload }` sesuai dengan `BaseRequest<T>` pattern di backend.
