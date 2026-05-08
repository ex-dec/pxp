# Configuration Reference

This document provides a complete reference for all configuration options in the library.

## Complete Configuration Example

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=myapp;Username=postgres;Password=password"
  },

  "Jwt": {
    "SecretKey": "your-secret-key-minimum-32-characters-for-hs256-algorithm",
    "Issuer": "https://your-application.com",
    "Audience": "https://your-application.com"
  },

  "Security": {
    "Provider": "Argon2id",
    "Argon2id": {
      "PasswordHash": {
        "MemorySizeKb": 131072,
        "Iterations": 3,
        "Parallelism": 4,
        "SaltSize": 16,
        "HashSize": 32
      }
    },
    "PBKDF2": {
      "PasswordHash": {
        "Iterations": 310000,
        "SaltSize": 16,
        "HashSize": 32,
        "Algorithm": "SHA256"
      }
    },
    "BCrypt": {
      "WorkFactor": 12
    }
  },

  "SSOAuth": {
    "Provider": "Keycloak",
    "Keycloak": {
      "BaseUrl": "https://auth.yourcompany.com",
      "Realm": "your-realm",
      "ClientId": "your-client-id",
      "ClientUuid": "client-uuid-from-keycloak",
      "ClientSecret": "your-client-secret",
      "RedirectUri": {
        "web": {
          "Login": "https://app.yourcompany.com/auth/callback",
          "Logout": "https://app.yourcompany.com/logout"
        },
        "mobile": {
          "Login": "yourapp://auth/callback",
          "Logout": "yourapp://logout"
        }
      },
      "SecretManager": {
        "Provider": "AWSSecretsManager",
        "SecretName": "prod/keycloak/client-secret",
        "Region": "ap-southeast-1"
      }
    }
  },

  "Redis": {
    "ConnectionString": "localhost:6379,password=redis-password,ssl=False"
  }
}
```

---

## Database Connection

Required for Entity Framework Core.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=myapp;Username=postgres;Password=password"
  }
}
```

| Setting             | Required | Description                  |
| ------------------- | -------- | ---------------------------- |
| `DefaultConnection` | Yes      | PostgreSQL connection string |

### Connection String Parameters

| Parameter  | Description                          |
| ---------- | ------------------------------------ |
| `Host`     | Database server hostname             |
| `Port`     | Database server port (default: 5432) |
| `Database` | Database name                        |
| `Username` | Database username                    |
| `Password` | Database password                    |
| `SSL Mode` | SSL mode (Prefer, Require, Disable)  |

---

## JWT Configuration

Required for authentication.

```json
{
  "Jwt": {
    "SecretKey": "your-secret-key-minimum-32-characters-for-hs256-algorithm",
    "Issuer": "https://your-application.com",
    "Audience": "https://your-application.com"
  }
}
```

| Setting     | Required | Description                          |
| ----------- | -------- | ------------------------------------ |
| `SecretKey` | Yes      | Signing key (min 32 chars for HS256) |
| `Issuer`    | Yes      | Token issuer identifier              |
| `Audience`  | Yes      | Token audience identifier            |

> [!CAUTION]
> Never commit secret keys to source control. Use environment variables or secret managers in production.

### Environment Variable Override

```bash
# Windows
set Jwt__SecretKey=your-production-secret-key

# Linux/macOS
export Jwt__SecretKey=your-production-secret-key
```

---

## Security (Password Hashing)

Configure password hashing algorithm.

### Provider Selection

```json
{
  "Security": {
    "Provider": "Argon2id"
  }
}
```

| Value      | Description                      |
| ---------- | -------------------------------- |
| `Argon2id` | Argon2id algorithm (recommended) |
| `PBKDF2`   | PBKDF2 algorithm                 |
| `BCrypt`   | BCrypt algorithm                 |

### Argon2id Options

```json
{
  "Security": {
    "Provider": "Argon2id",
    "Argon2id": {
      "PasswordHash": {
        "MemorySizeKb": 131072,
        "Iterations": 3,
        "Parallelism": 4,
        "SaltSize": 16,
        "HashSize": 32
      }
    }
  }
}
```

| Setting        | Type | Description  | Recommended  |
| -------------- | ---- | ------------ | ------------ |
| `MemorySizeKb` | int  | Memory in KB | 65536-131072 |
| `Iterations`   | int  | Time cost    | 3+           |
| `Parallelism`  | int  | Thread count | CPU count    |
| `SaltSize`     | int  | Salt bytes   | 16           |
| `HashSize`     | int  | Hash bytes   | 32           |

### PBKDF2 Options

```json
{
  "Security": {
    "Provider": "PBKDF2",
    "PBKDF2": {
      "PasswordHash": {
        "Iterations": 310000,
        "SaltSize": 16,
        "HashSize": 32,
        "Algorithm": "SHA256"
      }
    }
  }
}
```

| Setting      | Type   | Description     | Recommended            |
| ------------ | ------ | --------------- | ---------------------- |
| `Iterations` | int    | Iteration count | 310000 for SHA256      |
| `SaltSize`   | int    | Salt bytes      | 16                     |
| `HashSize`   | int    | Hash bytes      | 32                     |
| `Algorithm`  | string | Hash algo       | SHA256, SHA384, SHA512 |

### BCrypt Options

```json
{
  "Security": {
    "Provider": "BCrypt",
    "BCrypt": {
      "WorkFactor": 12
    }
  }
}
```

| Setting      | Type | Description | Recommended |
| ------------ | ---- | ----------- | ----------- |
| `WorkFactor` | int  | Cost factor | 10-14       |

---

## SSO / Keycloak Configuration

Optional. Configure for Single Sign-On.

```json
{
  "SSOAuth": {
    "Provider": "Keycloak",
    "Keycloak": {
      "BaseUrl": "https://auth.yourcompany.com",
      "Realm": "your-realm",
      "ClientId": "your-client-id",
      "ClientUuid": "client-uuid-from-keycloak",
      "ClientSecret": "your-client-secret",
      "RedirectUri": {
        "web": {
          "Login": "https://app.yourcompany.com/auth/callback",
          "Logout": "https://app.yourcompany.com/logout"
        },
        "mobile": {
          "Login": "yourapp://auth/callback",
          "Logout": "yourapp://logout"
        }
      }
    }
  }
}
```

### Keycloak Settings

| Setting        | Required | Description                            |
| -------------- | -------- | -------------------------------------- |
| `BaseUrl`      | Yes      | Keycloak server URL                    |
| `Realm`        | Yes      | Keycloak realm name                    |
| `ClientId`     | Yes      | OAuth2 client ID                       |
| `ClientUuid`   | Yes      | Keycloak client UUID (Admin API)       |
| `ClientSecret` | No\*     | Client secret (\*or use SecretManager) |
| `RedirectUri`  | Yes      | Platform-specific redirect URIs        |

### Redirect URI Configuration

```json
{
  "RedirectUri": {
    "web": {
      "Login": "https://app.yourcompany.com/auth/callback",
      "Logout": "https://app.yourcompany.com/logout"
    },
    "mobile": {
      "Login": "yourapp://auth/callback",
      "Logout": "yourapp://logout"
    },
    "desktop": {
      "Login": "http://localhost:8080/callback",
      "Logout": "http://localhost:8080/logout"
    }
  }
}
```

### Secret Manager Integration

```json
{
  "SSOAuth": {
    "Keycloak": {
      "SecretManager": {
        "Provider": "AWSSecretsManager",
        "SecretName": "prod/keycloak/client-secret",
        "Region": "ap-southeast-1"
      }
    }
  }
}
```

| Setting      | Description             |
| ------------ | ----------------------- |
| `Provider`   | Secret manager provider |
| `SecretName` | Secret identifier       |
| `Region`     | AWS region (for AWS)    |

---

## Redis Configuration

Required for role-based authorization caching.

```json
{
  "Redis": {
    "ConnectionString": "localhost:6379,password=redis-password,ssl=False"
  }
}
```

### Connection String Parameters

| Parameter        | Description                 |
| ---------------- | --------------------------- |
| `localhost:6379` | Host and port               |
| `password`       | Redis password              |
| `ssl`            | Enable SSL (True/False)     |
| `abortConnect`   | Abort if cannot connect     |
| `connectTimeout` | Connection timeout (ms)     |
| `syncTimeout`    | Sync operation timeout (ms) |

---

## Environment-Specific Configuration

### Development (appsettings.Development.json)

```json
{
  "Jwt": {
    "SecretKey": "development-secret-key-for-local-testing-only"
  },
  "Security": {
    "Provider": "BCrypt",
    "BCrypt": {
      "WorkFactor": 10
    }
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  }
}
```

### Production (appsettings.Production.json)

```json
{
  "Jwt": {
    "SecretKey": "${JWT_SECRET_KEY}"
  },
  "Security": {
    "Provider": "Argon2id",
    "Argon2id": {
      "PasswordHash": {
        "MemorySizeKb": 131072,
        "Iterations": 4,
        "Parallelism": 8,
        "SaltSize": 16,
        "HashSize": 32
      }
    }
  },
  "Redis": {
    "ConnectionString": "${REDIS_CONNECTION_STRING}"
  }
}
```

---

## Configuration Validation

Validate configuration at startup:

```csharp
public class ConfigurationValidator
{
    public static void Validate(IConfiguration configuration)
    {
        // JWT
        var jwtSecret = configuration["Jwt:SecretKey"];
        if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Length < 32)
            throw new InvalidOperationException("Jwt:SecretKey must be at least 32 characters");

        // Security Provider
        var securityProvider = configuration["Security:Provider"];
        var validProviders = new[] { "Argon2id", "PBKDF2", "BCrypt" };
        if (!validProviders.Contains(securityProvider))
            throw new InvalidOperationException($"Invalid Security:Provider: {securityProvider}");

        // Database
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(connectionString))
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required");
    }
}

// In Program.cs
ConfigurationValidator.Validate(builder.Configuration);
```

---

## Required vs Optional Configuration

| Configuration                         | Required | Used By                |
| ------------------------------------- | -------- | ---------------------- |
| `ConnectionStrings:DefaultConnection` | Yes      | AuthContext            |
| `Jwt:SecretKey`                       | Yes      | JwtService             |
| `Jwt:Issuer`                          | Yes      | JwtService             |
| `Jwt:Audience`                        | Yes      | JwtService             |
| `Security:Provider`                   | Yes      | PasswordHasher         |
| `Security:{Provider}`                 | Yes      | PasswordHasher options |
| `Redis:ConnectionString`              | Yes\*    | AuthorizationService   |
| `SSOAuth:*`                           | No       | SSO features           |

\*Required if using Private scope authorization

## Related Documentation

- [Getting Started](01-getting-started.md) - Initial setup
- [Extensions](10-extensions.md) - Service registration
- [Password Hashers](06-password-hashers.md) - Security options
- [SSO - Keycloak](07-sso-keycloak.md) - SSO configuration
