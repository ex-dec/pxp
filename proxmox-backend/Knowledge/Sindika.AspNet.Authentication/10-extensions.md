# Extensions

The library provides extension methods for registering authentication and authorization services with the dependency injection container.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Extensions;
```

## Available Extensions

| Extension               | Purpose                                    |
| ----------------------- | ------------------------------------------ |
| `AddDbAuthorization`    | Core authentication/authorization services |
| `AddPasswordSecurity`   | Password hashing services                  |
| `AddSSOAuthentications` | SSO/Keycloak services                      |

---

## AddDbAuthorization

Registers the core authentication and authorization services.

### Signature

```csharp
public static IServiceCollection AddDbAuthorization(this IServiceCollection services)
```

### Registered Services

| Service                   | Implementation                  | Lifetime  |
| ------------------------- | ------------------------------- | --------- |
| `AuthContext` (DbContext) | PostgreSQL                      | Factory   |
| `IHostedService`          | `SeederService`                 | Singleton |
| `IHostedService`          | `PageEventHostedService`        | Singleton |
| `IAuthenticationService`  | `AuthenticationService`         | Scoped    |
| `IAuthorizationService`   | `AuthorizationService`          | Scoped    |
| `ISynchronizeCache`       | `SynchronizeCache<AuthContext>` | Scoped    |
| `IJwtService`             | `JwtService`                    | Scoped    |

### Usage

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register core authentication services
builder.Services.AddDbAuthorization();

var app = builder.Build();
```

### Implementation

```csharp
public static IServiceCollection AddDbAuthorization(this IServiceCollection services)
{
    services.AddDbContextFactory<AuthContext>((serviceProvider, options) =>
    {
        var connectionService = serviceProvider
            .GetRequiredService<PostgresqlConnectionManager>();
        var connectionString = connectionService.GetConnectionString();
        options.UseNpgsql(connectionString);
        options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    });

    services.AddHostedService<SeederService>();
    services.AddHostedService<PageEventHostedService>();

    services.AddScoped<IAuthenticationService, AuthenticationService>();
    services.AddScoped<IAuthorizationService, AuthorizationService>();
    services.AddScoped<ISynchronizeCache, SynchronizeCache<AuthContext>>();
    services.AddScoped<IJwtService, JwtService>();

    return services;
}
```

---

## AddPasswordSecurity

Registers password hashing services based on configuration.

### Signature

```csharp
public static IServiceCollection AddPasswordSecurity(
    this IServiceCollection services,
    IConfiguration configuration)
```

### Configuration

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
  }
}
```

### Registered Services

| Provider   | Implementation                 | Lifetime  |
| ---------- | ------------------------------ | --------- |
| `Argon2id` | `Argon2IdPasswordHasher`       | Singleton |
| `PBKDF2`   | `Pbkdf2PasswordPasswordHasher` | Singleton |
| `BCrypt`   | `BCryptPasswordHasher`         | Singleton |

### Usage

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register password security with configuration
builder.Services.AddPasswordSecurity(builder.Configuration);

var app = builder.Build();
```

### Implementation

```csharp
public static IServiceCollection AddPasswordSecurity(
    this IServiceCollection services,
    IConfiguration configuration)
{
    var provider = configuration.GetValue<string>("Security:Provider");

    switch (provider)
    {
        case "Argon2id":
            services.Configure<Argon2HashOptions>(
                configuration.GetSection("Security:Argon2id:PasswordHash"));
            services.AddSingleton<IPasswordHasher, Argon2IdPasswordHasher>();
            break;

        case "PBKDF2":
            services.Configure<Pbkdf2Options>(
                configuration.GetSection("Security:PBKDF2:PasswordHash"));
            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordPasswordHasher>();
            break;

        case "BCrypt":
            services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
            break;

        default:
            throw new InvalidOperationException(
                $"Invalid password security provider: {provider}");
    }

    return services;
}
```

---

## AddSSOAuthentications

Registers SSO authentication services.

### Signature

```csharp
public static IServiceCollection AddSSOAuthentications(
    this IServiceCollection services,
    IConfiguration configuration)
```

### Configuration

```json
{
  "SSOAuth": {
    "Provider": "Keycloak",
    "Keycloak": {
      "BaseUrl": "https://auth.yourcompany.com",
      "Realm": "your-realm",
      "ClientId": "your-client-id",
      "ClientUuid": "client-uuid",
      "ClientSecret": "your-secret",
      "RedirectUri": {
        "web": {
          "Login": "https://app.yourcompany.com/auth/callback",
          "Logout": "https://app.yourcompany.com/logout"
        }
      }
    }
  }
}
```

### Registered Services

| Service                         | Implementation                  | Lifetime  |
| ------------------------------- | ------------------------------- | --------- |
| `SecretManager<KeycloakSecret>` | `SecretManager<KeycloakSecret>` | Singleton |
| `ISSOService`                   | `KeycloakAuthService`           | Scoped    |
| `IUserManagementService`        | `KeycloakAuthService`           | Scoped    |

### Usage

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register SSO authentication
builder.Services.AddSSOAuthentications(builder.Configuration);

var app = builder.Build();
```

### Implementation

```csharp
public static IServiceCollection AddSSOAuthentications(
    this IServiceCollection services,
    IConfiguration configuration)
{
    var provider = configuration.GetValue<string>("SSOAuth:Provider");

    switch (provider)
    {
        case "Keycloak":
            services.AddSingleton<SecretManager<KeycloakSecret>>();
            services.AddScoped<ISSOService, KeycloakAuthService>();
            services.AddScoped<IUserManagementService>(provider =>
                (IUserManagementService)provider.GetRequiredService<ISSOService>());
            break;

        default:
            throw new ArgumentException($"Invalid SSO provider: {provider}");
    }

    return services;
}
```

---

## Complete Registration Example

```csharp
using Sindika.AspNet.Authentication.Extensions;
using Sindika.AspNet.Authentication.Middleware;
using Sindika.AspNet.Common.Extensions;
using Sindika.AspNet.Connection.Extensions;

var builder = WebApplication.CreateBuilder(args);

// 1. Register PostgreSQL connection manager
builder.Services.AddPostgresqlConnection(builder.Configuration);

// 2. Register common services (cache, unit of work, etc.)
builder.Services.AddCommonServices<AuthContext>(builder.Configuration);

// 3. Register core authentication/authorization
builder.Services.AddDbAuthorization();

// 4. Register password security
builder.Services.AddPasswordSecurity(builder.Configuration);

// 5. Optional: Register SSO
builder.Services.AddSSOAuthentications(builder.Configuration);

builder.Services.AddControllers();

var app = builder.Build();

// Configure middleware pipeline
app.UseMiddleware<AuthenticationMiddleware>();
app.UseMiddleware<AuthorizationMiddleware>();

app.MapControllers();
app.Run();
```

## Custom Context Registration

When using a custom DbContext that extends `AuthContext`:

```csharp
public static class CustomExtensions
{
    public static IServiceCollection AddMyAppAuthorization<TContext>(
        this IServiceCollection services)
        where TContext : AuthContext
    {
        services.AddDbContextFactory<TContext>((serviceProvider, options) =>
        {
            var connectionService = serviceProvider
                .GetRequiredService<PostgresqlConnectionManager>();
            var connectionString = connectionService.GetConnectionString();
            options.UseNpgsql(connectionString);
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        services.AddHostedService<SeederService>();
        services.AddHostedService<PageEventHostedService>();

        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<ISynchronizeCache, SynchronizeCache<TContext>>();
        services.AddScoped<IJwtService, JwtService>();

        return services;
    }
}

// Usage
builder.Services.AddMyAppAuthorization<MyAppContext>();
```

## Related Documentation

- [Getting Started](01-getting-started.md) - Complete setup guide
- [Configuration Reference](14-configuration.md) - All configuration options
- [Password Hashers](06-password-hashers.md) - Password security details
- [SSO - Keycloak](07-sso-keycloak.md) - SSO integration details
