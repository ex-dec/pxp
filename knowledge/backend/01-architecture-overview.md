# Architecture Overview

## Introduction

Proxmox Provisioner Backend adalah REST API yang dibangun di atas **ASP.NET Core (.NET 10)** dengan arsitektur **Clean Architecture**. API ini berfungsi sebagai *middleware* antara frontend SPA dan **Proxmox VE Cluster**, memungkinkan user melakukan provisioning, manajemen lifecycle, dan konfigurasi virtual machine secara terprogram.

Backend ini dibangun di atas *Sindika ASP.NET Boilerplate* dengan sejumlah modifikasi dan ekstensi khusus untuk integrasi Proxmox.

---

## Technology Stack

| Category       | Technology                 | Version | Purpose                              |
| -------------- | -------------------------- | ------- | ------------------------------------ |
| **Runtime**    | .NET                       | 10.0    | Application runtime                  |
| **Framework**  | ASP.NET Core               | 10.0    | Web API framework                    |
| **ORM**        | Entity Framework Core      | 10.0.1  | Database access and migrations       |
| **Database**   | PostgreSQL (Npgsql)        | 17      | Primary relational database          |
| **Auth**       | ASP.NET Core Identity      | 10.0    | User management & JWT authentication |
| **API Docs**   | Swashbuckle (Swagger)      | —       | OpenAPI documentation                |
| **HTTP**       | HttpClient                 | Built-in | Proxmox REST API integration        |

---

## Architecture Pattern

Proyek ini mengikuti **Clean Architecture** di mana dependensi mengalir ke dalam — *outer layer* bergantung pada *inner layer*, tidak pernah sebaliknya.

```
┌──────────────────────────────────────────────────┐
│                   API Layer                      │
│  Controllers, Request Models, Middlewares        │
├──────────────────────────────────────────────────┤
│              Application Layer                   │
│  Services, Interfaces, DTOs                      │
├──────────────────────────────────────────────────┤
│               Domain Layer                       │
│  Entities (PveServer, AppUser)                   │
├──────────────────────────────────────────────────┤
│            Infrastructure Layer                  │
│  DataContext (EF Core), Repositories             │
├──────────────────────────────────────────────────┤
│        Cross-Cutting Concerns                    │
│  Extensions, Common, Configuration, Models       │
└──────────────────────────────────────────────────┘
```

---

## Project Structure

```
ProxmoxProvisioner.API/
├── Program.cs                          # Application entry point & DI bootstrap
├── appsettings.json                    # Configuration (DB, Proxmox, JWT, Network)
│
├── API/                                # Presentation Layer
│   ├── Controllers/
│   │   ├── BaseController.cs           # Abstract base with auth helpers
│   │   ├── ServersController.cs        # VM lifecycle endpoints
│   │   └── UsersController.cs          # User management endpoints
│   ├── Middlewares/                     # Custom middleware pipeline
│   └── Models/                         # API request/response models
│       └── Server/
│           ├── CreateServerRequest.cs
│           ├── UpdateServerRequest.cs
│           ├── ResetPasswordRequest.cs
│           └── NetworkInfoResponse.cs
│
├── Application/                        # Business Logic Layer
│   ├── DTOs/
│   │   └── Server/
│   │       ├── ServerCreateParam.cs    # Create parameter DTO
│   │       ├── ServerUpdateParam.cs    # Update parameter DTO
│   │       └── ServerActionResult.cs   # Action result DTO
│   ├── Interfaces/
│   │   ├── Repositories/
│   │   │   └── IServerRepository.cs
│   │   └── Services/
│   │       ├── IProxmoxService.cs      # Proxmox API contract + VmStatus, CloudInitOptions
│   │       └── IServerService.cs       # Business logic contract
│   └── Services/
│       ├── ProxmoxService.cs           # Proxmox VE API integration
│       └── ServerService.cs            # Server business logic
│
├── Domain/                             # Core Business Entities
│   └── Entities/
│       ├── AppUser.cs                  # Extends IdentityUser
│       ├── AppRole.cs                  # Custom role entity
│       └── PveServer.cs               # Virtual machine entity
│
├── Infrastructure/                     # Data Access Layer
│   ├── DataContext/
│   │   └── Context.cs                  # EF Core DbContext
│   └── Repositories/
│       └── ServerRepository.cs         # Server data access
│
├── Extensions/                         # DI Registration & Configuration
│   ├── ServiceExtensions.cs
│   ├── RepositoryExtensions.cs
│   ├── AuthenticationExtensions.cs
│   ├── CorsExtensions.cs
│   └── SwaggerExtensions.cs
│
├── Common/                             # Shared Utilities
│   ├── Exceptions/                     # Custom exception types
│   └── RequestResponse/               # Standardized response helpers
│
├── Models/                             # Configuration Models
│   ├── ProxmoxSettings.cs             # Proxmox connection + network config
│   └── JwtSettings.cs                 # JWT authentication config
│
└── Migrations/                         # EF Core Database Migrations
```

---

## System Architecture Diagram

```
┌──────────────────────────────────────────────────────────────────┐
│                      Frontend SPA                                │
│                  React + TypeScript + Vite                        │
└──────────────────────────┬───────────────────────────────────────┘
                           │ HTTPS / JWT Bearer
                           ▼
┌──────────────────────────────────────────────────────────────────┐
│                 Backend API (.NET 10)                             │
│  ┌────────────────┐  ┌────────────────────────────────────────┐  │
│  │ServersController│  │       ServerService                    │  │
│  │  (REST API)     │──│  - CreateServerAsync                   │  │
│  │                 │  │  - Start/Stop/Restart/DeleteServerAsync│  │
│  │                 │  │  - ResetVmPasswordAsync                │  │
│  │                 │  │  - GetNetworkInfoAsync                 │  │
│  └────────────────┘  └───────────┬────────────────────────────┘  │
│                                  │                                │
│                       ┌──────────┴──────────┐                    │
│                       │   ProxmoxService     │                    │
│                       │  (Proxmox VE API)    │                    │
│                       └──────────┬──────────┘                    │
└──────────────────────────────────┼────────────────────────────────┘
                                   │ PVEAPIToken Auth
                                   ▼
                    ┌──────────────────────────────┐
                    │      Proxmox VE Cluster       │
                    │  - VM Templates (Cloud-Init)  │
                    │  - QEMU Guest Agent           │
                    │  - Network Bridge (local)     │
                    └──────────────────────────────┘

┌──────────────────────────────────────────────────────────────────┐
│  PostgreSQL 17                                                    │
│  ┌────────────┐  ┌────────────┐  ┌──────────────┐               │
│  │ AspNetUsers │  │ AspNetRoles│  │ dbs000_pve.. │               │
│  │  (Identity) │  │            │  │  (PveServer)  │               │
│  └────────────┘  └────────────┘  └──────────────┘               │
└──────────────────────────────────────────────────────────────────┘
```

---

## Key Design Principles

1. **Clean Architecture**: Dependencies flow inward. Controllers → Services → Repositories → Entities. Proxmox API interaction is encapsulated in `ProxmoxService`.

2. **Soft Delete**: Entitas `PveServer` tidak pernah dihapus secara fisik. Field `IsActive`, `DeletedDate`, dan `DeletedBy` menandai status penghapusan.

3. **Audit Trail**: Setiap entitas memiliki `CreatedDate`, `CreatedBy`, `UpdatedDate`, `UpdatedBy`, `DeletedDate`, dan `DeletedBy`.

4. **Ownership-Based Access Control**: User biasa hanya dapat mengakses server miliknya sendiri. Admin dapat mengakses semua server.

5. **Proxmox as Source of Truth**: Untuk data real-time seperti IP address dan status VM, Proxmox VE API digunakan sebagai sumber data utama (bukan database lokal).

6. **Background IP Sync**: Setelah provisioning VM, IP address diambil secara asinkron via background task dengan mekanisme polling retry hingga 5 menit.
