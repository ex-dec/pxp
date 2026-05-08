# Configuration

## Introduction

The boilerplate uses the standard ASP.NET Core configuration system with `appsettings.json` files. Configuration is organized into logical sections covering authentication, database connections, caching, storage, logging, and external service integrations. Sensitive values use a placeholder pattern for secret management.

---

## Configuration Files

| File                           | Purpose                           | Gitignored |
| ------------------------------ | --------------------------------- | ---------- |
| `appsettings.json`             | Production configuration template | No         |
| `appsettings.Development.json` | Development environment overrides | Yes        |

---

## Secret Management — Placeholder Pattern

Production `appsettings.json` uses a double-curly-brace placeholder pattern for sensitive values:

```json
"SecretKey": "{{ JwtSettings__SecretKey }}"
```

The placeholder format follows the **ASP.NET Core environment variable naming convention** using double underscores (`__`) as section separators:

```
{{ Section__SubSection__Key }}
```

These placeholders are resolved at runtime through one of:

- **Environment variables** — Set at the container/host level
- **HashiCorp Vault** — Via `Sindika.AspNet.SecretManager`
- **Sindika Connection Managers** — Via `PostgresqlConnectionManager`, `RedisConnectionManager`, etc.

---

## Configuration Sections

### JwtSettings

Controls JWT token generation and validation:

```json
{
  "JwtSettings": {
    "SecretKey": "{{ JwtSettings__SecretKey }}",
    "Audience": "{{ JwtSettings__Audience }}",
    "Issuer": "{{ JwtSettings__Issuer }}"
  }
}
```

### Database — PostgreSQL

```json
{
  "DatabaseSettings": {
    "PostgreSql": {
      "Host": "{{ DatabaseSettings__PostgreSql__Host }}",
      "Port": "{{ DatabaseSettings__PostgreSql__Port }}",
      "Database": "{{ DatabaseSettings__PostgreSql__Database }}",
      "Username": "{{ DatabaseSettings__PostgreSql__Username }}",
      "Password": "{{ DatabaseSettings__PostgreSql__Password }}",
      "MinPoolSize": 5,
      "MaxPoolSize": 50,
      "ConnectionTimeout": 30
    }
  }
}
```

### Cache — Redis

```json
{
  "DatabaseSettings": {
    "Redis": {
      "Server": "{{ DatabaseSettings__Redis__Server }}",
      "Port": "{{ DatabaseSettings__Redis__Port }}",
      "Password": "{{ DatabaseSettings__Redis__Password }}",
      "Database": "{{ DatabaseSettings__Redis__Database }}",
      "Ssl": false
    }
  }
}
```

### Storage

Supports multiple cloud storage providers. Only one provider is active at a time:

```json
{
    "StorageSettings": {
        "ActiveProvider": "MinIO",
        "MinIO": {
            "Endpoint": "{{ StorageSettings__MinIO__Endpoint }}",
            "Port": "{{ StorageSettings__MinIO__Port }}",
            "AccessKey": "{{ StorageSettings__MinIO__AccessKey }}",
            "SecretKey": "{{ StorageSettings__MinIO__SecretKey }}",
            "BucketName": "{{ StorageSettings__MinIO__BucketName }}",
            "UseSSL": false
        },
        "DigitalOceanSpaces": { ... },
        "Wasabi": { ... },
        "GoogleCloud": { ... },
        "AzureBlob": { ... }
    }
}
```

### SSO — Keycloak

```json
{
  "SSOAuth": {
    "Keycloak": {
      "AuthUrl": "{{ SSOAuth__Keycloak__AuthUrl }}",
      "TokenUrl": "{{ SSOAuth__Keycloak__TokenUrl }}",
      "LogoutUrl": "{{ SSOAuth__Keycloak__LogoutUrl }}",
      "ClientId": "{{ SSOAuth__Keycloak__ClientId }}",
      "ClientSecret": "{{ SSOAuth__Keycloak__ClientSecret }}",
      "Platforms": {
        "web": {
          "RedirectUri": "{{ SSOAuth__Keycloak__Platforms__web__RedirectUri }}",
          "PostLogoutRedirectUri": "{{ SSOAuth__Keycloak__Platforms__web__PostLogoutRedirectUri }}"
        }
      }
    }
  }
}
```

### Enrichment

Controls request enrichment features:

```json
{
  "EnrichmentSettings": {
    "BatchAmount": 500,
    "IsEnabled": true
  }
}
```

### Validation

Controls validation middleware behavior:

```json
{
  "ValidationSettings": {
    "IsEnabled": true
  }
}
```

### AI Service (Optional)

```json
{
  "AiSettings": {
    "BaseUrl": "{{ AiSettings__BaseUrl }}"
  }
}
```

### Realtime Service (Optional)

```json
{
  "RealtimeSettings": {
    "BaseUrl": "{{ RealtimeSettings__BaseUrl }}"
  }
}
```

---

## Development Configuration

The `appsettings.Development.json` provides actual values for local development:

```json
{
  "JwtSettings": {
    "SecretKey": "actual-dev-secret-key",
    "Audience": "localhost",
    "Issuer": "localhost"
  },
  "DatabaseSettings": {
    "PostgreSql": {
      "Host": "localhost",
      "Port": "5432",
      "Database": "myapp_dev",
      "Username": "postgres",
      "Password": "postgres"
    },
    "Redis": {
      "Server": "localhost",
      "Port": "6379",
      "Password": "",
      "Database": "0"
    }
  }
}
```

> **Important:** `appsettings.Development.json` is gitignored and must be created manually by each developer.

---

## Serilog Logging Configuration

### Configuration in `appsettings.json`

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.Hosting.Lifetime": "Information",
        "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "theme": "Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme::Code, Serilog.Sinks.Console",
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
        }
      }
    ],
    "Enrich": ["FromLogContext"]
  }
}
```

### LoggingConfiguration Class

```csharp
public static class LoggingConfiguration
{
    public static void Configure(WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, services, configuration) =>
        {
            configuration.ReadFrom.Configuration(context.Configuration);
        });
    }
}
```

### Usage in `Program.cs`

```csharp
LoggingConfiguration.Configure(builder);
```

### Logging Best Practices

- Use structured logging: `_logger.LogInformation("Processing {EntityId}", id)`
- Use `LogWarning` for expected errors (404, 401)
- Use `LogError` for unexpected errors (500, unhandled)
- Override EF Core command logging to `Warning` to reduce noise

---

## Mapster Configuration

### MapsterConfiguration Class

```csharp
public static class MapsterConfiguration
{
    public static void Configure()
    {
        // Global settings
        TypeAdapterConfig.GlobalSettings.Default
            .NameMatchingStrategy(NameMatchingStrategy.Flexible);

        // Custom mapping rules
        TypeAdapterConfig<SourceType, DestType>.NewConfig()
            .Map(dest => dest.TargetProperty, src => src.SourceProperty);
    }
}
```

### Usage in `Program.cs`

```csharp
MapsterConfiguration.Configure();
```

### Default Behavior

With `NameMatchingStrategy.Flexible`, Mapster automatically maps properties with matching names, ignoring case and underscores. Custom mappings are only needed when property names differ between source and destination types.

---

## Environment Variables

The application loads environment variables via:

```csharp
builder.Configuration.AddEnvironmentVariables();
```

Environment variables override `appsettings.json` values using the double-underscore convention:

```bash
# Sets JwtSettings:SecretKey
export JwtSettings__SecretKey="my-secret-key"

# Sets DatabaseSettings:PostgreSql:Host
export DatabaseSettings__PostgreSql__Host="db.example.com"
```

---

## Loading Configuration at Startup

### Secret Fetching

The boilerplate fetches secrets at startup before running health checks:

```csharp
// Fetch secrets from Vault or connection managers
using var scope = app.Services.CreateScope();
var redisService = scope.ServiceProvider.GetRequiredService<RedisConnectionManager>();
redisService.GetConnectionString(); // Triggers secret fetch

var postgresService = scope.ServiceProvider.GetRequiredService<PostgresqlConnectionManager>();
postgresService.GetConnectionString(); // Triggers secret fetch
```

### Health Checks

After secret resolution, health checks validate that all services are reachable:

```csharp
var healthChecker = new HealthCheckHelper(logger);
healthChecker.RunCheck("Redis", () => redisService.HealthCheck());
healthChecker.RunCheck("PostgreSQL", () => postgresService.HealthCheck());
healthChecker.RunCheck("JWT", () => jwtService.HealthCheck());
```

The `HealthCheckHelper` retries failed checks with configurable retry logic before failing the application startup.
