# Sindika.AspNet.Authentication Library Overview

## Introduction

**Sindika.AspNet.Authentication** is an internal authentication and authorization library designed for ASP.NET Core backend applications. It provides a comprehensive solution for handling user authentication, role-based access control, password security, and Single Sign-On (SSO) integration.

## Version Information

- **Current Version**: 1.14.5
- **Target Framework**: .NET 9.0
- **License**: MIT
- **Author**: Willy Achmat Fauzi
- **Company**: PT Sinergi Dimensi Informatika

## Key Features

| Feature                      | Description                                         |
| ---------------------------- | --------------------------------------------------- |
| **JWT Authentication**       | Token generation, validation, and claims extraction |
| **Password Hashing**         | Multiple algorithms: BCrypt, Argon2id, PBKDF2       |
| **SSO Integration**          | Keycloak-based Single Sign-On                       |
| **Role-Based Authorization** | Page/Event-based permission system                  |
| **Redis Caching**            | High-performance role permission caching            |
| **Automatic Seeding**        | Predefined languages, timezones, and events         |
| **Endpoint Protection**      | Scope-based attribute system                        |

## Dependencies

The library depends on the following packages:

| Package                                         | Version | Purpose                        |
| ----------------------------------------------- | ------- | ------------------------------ |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 9.0.1   | JWT authentication             |
| `BCrypt.Net-Next`                               | 4.0.3   | BCrypt password hashing        |
| `Konscious.Security.Cryptography.Argon2`        | 1.3.1   | Argon2id password hashing      |
| `Npgsql.EntityFrameworkCore.PostgreSQL`         | 9.0.0   | PostgreSQL database provider   |
| `Microsoft.EntityFrameworkCore.Tools`           | 9.0.0   | EF Core tooling                |
| `Sindika.AspNet.Common`                         | 1.10.6  | Common entities and interfaces |
| `Sindika.AspNet.Connection`                     | 1.0.0   | Database connection management |
| `Sindika.AspNet.Exception`                      | 1.0.0   | Custom exception types         |
| `Sindika.AspNet.SecretManager`                  | 1.0.1   | Secret management              |

## Installation

Install the library using the .NET CLI:

```bash
dotnet add package Sindika.AspNet.Authentication
```

Or via Package Manager Console:

```powershell
Install-Package Sindika.AspNet.Authentication
```

## Quick Start

### 1. Register Services

In your `Program.cs`:

```csharp
using Sindika.AspNet.Authentication.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register authentication and authorization services
builder.Services.AddDbAuthorization();

// Optional: Add password security with your preferred provider
builder.Services.AddPasswordSecurity(builder.Configuration);

// Optional: Add SSO authentication (Keycloak)
builder.Services.AddSSOAuthentications(builder.Configuration);

var app = builder.Build();
```

### 2. Configure Middleware

```csharp
// Add authentication middleware
app.UseMiddleware<AuthenticationMiddleware>();

// Add authorization middleware
app.UseMiddleware<AuthorizationMiddleware>();

app.MapControllers();
app.Run();
```

### 3. Protect Endpoints

```csharp
using Sindika.AspNet.Authentication.Attributes;

[ApiController]
[Route("api/[controller]")]
[Page(name: "Users", description: "User Management")]
public class UsersController : ControllerBase
{
    [HttpGet]
    [PublicScope] // No authentication required
    public IActionResult GetPublicInfo() => Ok();

    [HttpGet("profile")]
    [ProtectedScope] // Authentication required
    public IActionResult GetProfile() => Ok();

    [HttpPost]
    [PrivateScope] // Authentication + Role-based authorization
    [Event("insert")]
    public IActionResult CreateUser() => Ok();
}
```

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                    HTTP Request                              │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│              AuthenticationMiddleware                        │
│  - Extract JWT from Authorization header                     │
│  - Validate token and set HttpContext.User                   │
│  - Skip for PublicScope endpoints                           │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│              AuthorizationMiddleware                         │
│  - Check scope attributes (Public/Protected/Private)         │
│  - Verify role access via Redis cache                       │
│  - Check Page + Event permissions                           │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                   Controller Action                          │
└─────────────────────────────────────────────────────────────┘
```

## Namespace Structure

| Namespace                                  | Contents                      |
| ------------------------------------------ | ----------------------------- |
| `Sindika.AspNet.Authentication.Data`       | AuthContext DbContext         |
| `Sindika.AspNet.Authentication.Attributes` | Scope and metadata attributes |
| `Sindika.AspNet.Authentication.Middleware` | Request pipeline middlewares  |
| `Sindika.AspNet.Authentication.Services`   | Service implementations       |
| `Sindika.AspNet.Authentication.Interfaces` | Service contracts             |
| `Sindika.AspNet.Authentication.Extensions` | DI extension methods          |
| `sindika.aspnet.authentication.DTOs`       | Data transfer objects         |

## Related Documentation

- [Getting Started](01-getting-started.md)
- [AuthContext](02-auth-context.md)
- [Attributes](03-attributes.md)
- [Middlewares](04-middlewares.md)
- [Configuration Reference](14-configuration.md)
