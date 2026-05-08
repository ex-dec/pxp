# Sindika.AspNet.Connection - Secret Management

## Overview

The Sindika.AspNet.Connection library integrates with `Sindika.AspNet.SecretManager` to provide secure credential management for all connection modules. This enables storing sensitive information like passwords and tokens in external secret providers rather than in configuration files.

## Core Concepts

### How It Works

1. **Configuration**: Connection settings in `appsettings.json` include a `SecretManager` section
2. **Initialization**: `FetchSecret()` is called at application startup
3. **Retrieval**: Credentials are fetched from the configured secret provider
4. **Application**: Retrieved credentials are applied to the settings object
5. **Validation**: Settings are validated after credential application

```
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│  appsettings    │───▶│ SecretManager    │───▶│ Secret Provider │
│  (non-secret)   │    │ (FetchSecret)    │    │ (Vault, AWS...)│
└─────────────────┘    └──────────────────┘    └─────────────────┘
                              │
                              ▼
                       ┌──────────────────┐
                       │ ConnectionManager │
                       │ (with credentials)│
                       └──────────────────┘
```

---

## Configuration Pattern

Each connection module supports secret management through a nested configuration section:

```json
{
  "RabbitmqSettings": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "", // Can be empty if using secret manager
    "VirtualHost": "/",
    "SecretManager": {
      "Provider": "vault",
      "SecretName": "rabbitmq/credentials"
    }
  }
}
```

### SecretManager Properties

| Property     | Type   | Description                                     |
| ------------ | ------ | ----------------------------------------------- |
| `Provider`   | string | Secret provider type (e.g., "vault", "aws", "") |
| `SecretName` | string | Name/path of the secret in the provider         |

### Fallback Behavior

If `SecretManager.Provider` is empty or not configured, credentials are read directly from appsettings.json:

```csharp
if (string.IsNullOrEmpty(_secretManager.Settings.Provider))
{
    _logger.LogWarning("No secret provider configured, using appsettings value.");
}
else
{
    _secretManager.Initialize();
    var secret = await _secretManager.GetSecretAsync();
    // Apply secret values to settings
}
```

---

## Secret Classes

Each connection module has a corresponding secret class that defines the expected credential structure.

### DatabaseSecret Base Class

Most modules extend `DatabaseSecret`:

```csharp
public class DatabaseSecret : ISecrets
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public void Validate() { ... }
    public void FromDictionary(IDictionary<string, object> dictionary) { ... }
}
```

### Module-Specific Secrets

| Module     | Secret Class                        | Properties         |
| ---------- | ----------------------------------- | ------------------ |
| PostgreSQL | `PostgresqlSecret : DatabaseSecret` | Username, Password |
| MongoDB    | `MongoDbSecret : DatabaseSecret`    | Username, Password |
| RabbitMQ   | `RabbitmqSecret : DatabaseSecret`   | Username, Password |
| Citus      | `CitusSecret : DatabaseSecret`      | Username, Password |
| MQTT       | `MqttSecret : DatabaseSecret`       | Username, Password |
| Redis      | `RedisSecret : ISecrets`            | Password           |
| InfluxDB   | `InfluxDbSecret : DatabaseSecret`   | Token              |
| Kafka      | `KafkaSecret : ISecrets`            | SslKeyPassword     |

### Custom Secret Implementation

Redis and Kafka have custom implementations:

```csharp
// RedisSecret.cs
public class RedisSecret : ISecrets
{
    public string Password { get; set; } = string.Empty;

    public void FromDictionary(IDictionary<string, object> dictionary)
    {
        if (dictionary.TryGetValue(nameof(Password), out var passwordObj))
        {
            Password = Convert.ToString(passwordObj) ?? string.Empty;
        }
    }

    public void Validate()
    {
        if (string.IsNullOrEmpty(Password))
            throw new ArgumentException("Password cannot be empty");
    }
}

// KafkaSecret.cs
public class KafkaSecret : ISecrets
{
    public string SslKeyPassword { get; set; } = string.Empty;

    public void FromDictionary(IDictionary<string, object> dictionary)
    {
        if (dictionary.TryGetValue(nameof(SslKeyPassword), out var value))
        {
            SslKeyPassword = Convert.ToString(value) ?? string.Empty;
        }
    }

    public void Validate()
    {
        if (string.IsNullOrEmpty(SslKeyPassword))
            throw new ArgumentException("SslKeyPassword cannot be empty");
    }
}
```

---

## FetchSecret Pattern

Every `ConnectionManager` follows the same pattern for fetching secrets:

```csharp
public async Task FetchSecret()
{
    try
    {
        if (string.IsNullOrEmpty(_secretManager.Settings.Provider))
        {
            _logger.LogWarning("No PostgreSQL secret provider configured, using appsettings value.");
        }
        else
        {
            _secretManager.Initialize();
            var secret = await _secretManager.GetSecretAsync();
            _settings.Username = secret.Username;
            _settings.Password = secret.Password;
        }

        ValidateSettings();
    }
    catch (ArgumentException ex)
    {
        _logger.LogError(ex, "PostgreSQL settings validation failed: {Message}", ex.Message);
        throw;
    }
}
```

---

## Service Registration

Secret managers are registered during service configuration:

```csharp
public static IServiceCollection AddPostgresql(
    this IServiceCollection services,
    IConfiguration configuration)
{
    // Register settings
    services.Configure<PostgresqlSettings>(
        configuration.GetSection("PostgresqlSettings"));

    // Register secret manager settings
    services.Configure<SecretManagerSettings<PostgresqlSecret>>(
        configuration.GetSection("PostgresqlSettings:SecretManager"));

    // Register secret manager
    services.AddSingleton<SecretManager<PostgresqlSecret>>();

    // Register connection manager
    services.AddSingleton<PostgresqlConnectionManager>();

    return services;
}
```

---

## Startup Initialization

Call `FetchSecret()` after building the app but before running:

```csharp
var app = builder.Build();

// Fetch secrets for all connection managers
var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

var rabbitmqManager = app.Services.GetRequiredService<RabbitmqConnectionManager>();
await rabbitmqManager.FetchSecret();

var redisManager = app.Services.GetRequiredService<RedisConnectionManager>();
await redisManager.FetchSecret();

app.Run();
```

---

## Environment-Based Configuration

### Development (direct credentials)

```json
{
  "PostgresqlSettings": {
    "Host": "localhost",
    "Username": "dev_user",
    "Password": "dev_password",
    "SecretManager": {
      "Provider": ""
    }
  }
}
```

### Production (secret provider)

```json
{
  "PostgresqlSettings": {
    "Host": "prod-db.example.com",
    "Username": "",
    "Password": "",
    "SecretManager": {
      "Provider": "vault",
      "SecretName": "postgres/prod/credentials"
    }
  }
}
```

### Using Environment Variables

```csharp
configuration.AddEnvironmentVariables();
```

```bash
# Override secret manager settings via environment
POSTGRESQLSETTINGS__SECRETMANAGER__PROVIDER=vault
POSTGRESQLSETTINGS__SECRETMANAGER__SECRETNAME=postgres/prod/credentials
```

---

## Password Masking

All settings classes implement `ToString()` with password masking for safe logging:

```csharp
public override string ToString()
{
    var maskedPassword = string.IsNullOrEmpty(Password) ? "null" : "****";
    return $"Host: {Host}, Port: {Port}, Username: {Username}, Password: {maskedPassword}";
}
```

This ensures passwords are never accidentally logged:

```csharp
_logger.LogInformation("PostgreSQL settings: {Settings}", _settings.ToString());
// Output: "PostgreSQL settings: Host: localhost, Port: 5432, Username: admin, Password: ****"
```

---

## Error Handling

Secret fetching errors are logged and re-thrown:

```csharp
catch (ArgumentException ex)
{
    _logger.LogError(ex, "Settings validation failed: {Message}", ex.Message);
    throw;  // Fail fast on configuration errors
}
```

**Common errors:**

- Secret provider not available
- Secret not found
- Invalid credential format
- Validation failure after applying secrets

---

## Best Practices

### 1. Fail Fast

Always call `FetchSecret()` at application startup to catch configuration errors early:

```csharp
try
{
    await connectionManager.FetchSecret();
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Failed to fetch secrets, shutting down");
    throw;
}
```

### 2. Use Environment-Specific Configuration

```csharp
builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();
```

### 3. Never Commit Secrets

Use `.gitignore` for local secret files:

```gitignore
appsettings.Development.json
appsettings.Local.json
secrets.json
```

### 4. Rotate Secrets Regularly

Secret providers like Vault support secret rotation. Application restart is required to pick up new credentials.

### 5. Monitor Secret Fetch Failures

Set up alerting for secret fetch errors in production:

```csharp
_logger.LogCritical("Failed to fetch secrets from {Provider}", provider);
```

---

## Supported Secret Providers

The library supports any provider implemented by `Sindika.AspNet.SecretManager`:

| Provider              | Description                  | Provider Name |
| --------------------- | ---------------------------- | ------------- |
| HashiCorp Vault       | Enterprise secret management | `vault`       |
| AWS Secrets Manager   | AWS cloud secrets            | `aws`         |
| Azure Key Vault       | Azure cloud secrets          | `azure`       |
| Environment Variables | Local development            | `env`         |

Refer to `Sindika.AspNet.SecretManager` documentation for provider configuration details.

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Best Practices](./13-best-practices.md) - Usage guidelines
