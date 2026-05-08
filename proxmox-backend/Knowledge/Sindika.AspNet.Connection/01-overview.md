# Sindika.AspNet.Connection - Overview

## Introduction

**Sindika.AspNet.Connection** is a .NET library designed to simplify and standardize connection management for various external services in ASP.NET Core applications. It provides robust tools to configure, validate, and manage connections to databases, message brokers, and other infrastructure services.

## Package Information

| Property         | Value                          |
| ---------------- | ------------------------------ |
| Package ID       | `Sindika.AspNet.Connection`    |
| Version          | 1.6.3                          |
| Target Framework | .NET 9.0                       |
| License          | MIT                            |
| Authors          | Willy Achmat Fauzi             |
| Company          | PT Sinergi Dimensi Informatika |

## Installation

Add the NuGet package reference to your project:

```xml
<PackageReference Include="Sindika.AspNet.Connection" Version="1.6.3" />
```

Or via .NET CLI:

```bash
dotnet add package Sindika.AspNet.Connection --version 1.6.3
```

## Supported Services

The library provides comprehensive connection management for 8 different services:

| Service        | Namespace                              | Description                                    |
| -------------- | -------------------------------------- | ---------------------------------------------- |
| **RabbitMQ**   | `Sindika.AspNet.Connection.Rabbitmq`   | Message broker with publish/subscribe patterns |
| **PostgreSQL** | `Sindika.AspNet.Connection.Postgresql` | Relational database                            |
| **Redis**      | `Sindika.AspNet.Connection.Redis`      | In-memory data store and cache                 |
| **MongoDB**    | `Sindika.AspNet.Connection.MongoDb`    | NoSQL document database                        |
| **InfluxDB**   | `Sindika.AspNet.Connection.InfluxDb`   | Time-series database                           |
| **MQTT**       | `Sindika.AspNet.Connection.Mqtt`       | IoT messaging protocol                         |
| **Kafka**      | `Sindika.AspNet.Connection.Kafka`      | Distributed message streaming                  |
| **Citus**      | `Sindika.AspNet.Connection.Citus`      | Distributed PostgreSQL database                |

## Dependencies

The library relies on the following packages:

| Dependency                              | Version   | Purpose           |
| --------------------------------------- | --------- | ----------------- |
| `RabbitMQ.Client`                       | 7.0.0     | RabbitMQ client   |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 8.0.8     | PostgreSQL driver |
| `StackExchange.Redis`                   | 2.8.16    | Redis client      |
| `MongoDB.Driver`                        | 3.2.1     | MongoDB driver    |
| `InfluxDB.Client`                       | 4.18.0    | InfluxDB client   |
| `MQTTnet`                               | 4.3.3.952 | MQTT client       |
| `Confluent.Kafka`                       | 2.5.3     | Kafka client      |
| `Sindika.AspNet.SecretManager`          | 1.0.1     | Secret management |
| `Microsoft.Extensions.Caching.Memory`   | 9.0.1     | Memory caching    |

## Quick Start

### 1. Add Configuration

Add connection settings to your `appsettings.json`:

```json
{
  "RabbitmqSettings": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "VirtualHost": "/"
  },
  "PostgresqlSettings": {
    "Host": "localhost",
    "Port": "5432",
    "Database": "mydb",
    "Username": "postgres",
    "Password": "password",
    "SSLMode": "Prefer",
    "MaxPoolSize": "20"
  },
  "RedisSettings": {
    "Host": "localhost",
    "Port": 6379,
    "DefaultDatabase": 0
  }
}
```

### 2. Register Services

In `Program.cs`, register the connection services you need:

```csharp
using Sindika.AspNet.Connection.Rabbitmq;
using Sindika.AspNet.Connection.Postgresql;
using Sindika.AspNet.Connection.Redis;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// Add environment variables
configuration.AddEnvironmentVariables();

// Register connection services
builder.Services.AddRabbitMQ(configuration);
builder.Services.AddPostgresql(configuration);
builder.Services.AddRedis(configuration);

var app = builder.Build();
```

### 3. Initialize Connections

For services that require secret fetching, initialize them at application startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate connections
var rabbitmqManager = app.Services.GetRequiredService<RabbitmqConnectionManager>();
await rabbitmqManager.FetchSecret();

var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

var redisManager = app.Services.GetRequiredService<RedisConnectionManager>();
await redisManager.FetchSecret();
```

### 4. Use Services

Inject and use the connection services in your classes:

```csharp
public class MyService
{
    private readonly RabbitmqService _rabbitmqService;
    private readonly PostgresqlConnectionManager _postgresqlManager;

    public MyService(
        RabbitmqService rabbitmqService,
        PostgresqlConnectionManager postgresqlManager)
    {
        _rabbitmqService = rabbitmqService;
        _postgresqlManager = postgresqlManager;
    }

    public async Task DoWorkAsync()
    {
        // Use RabbitMQ to publish a message
        var exchangeConfig = new RabbitmqExchangeConfig
        {
            Name = "my-exchange",
            Type = ExchangeType.Direct,
            Durable = true
        };

        await _rabbitmqService.PublishMessageAsync(
            exchangeConfig,
            "my-routing-key",
            "Hello, World!");

        // Use PostgreSQL connection string
        var connectionString = _postgresqlManager.GetConnectionString();
        // Use with your DbContext or direct Npgsql connection
    }
}
```

## Core Features

### Unified Configuration Pattern

All services follow a consistent configuration pattern using ASP.NET Core's Options pattern:

```csharp
services.Configure<ServiceSettings>(configuration.GetSection("ServiceSettings"));
```

### Secret Management Integration

The library integrates with `Sindika.AspNet.SecretManager` for secure credential management. Credentials can be:

- Provided directly in appsettings.json (development)
- Fetched from external secret providers (production)

### Health Checking

Each service provides a health checker class to verify connection status:

```csharp
var healthChecker = app.Services.GetRequiredService<RabbitmqHealthChecker>();
await healthChecker.CheckRabbitmqHealthAsync();
```

### Connection Resilience

Built-in retry logic and connection recovery for supported services:

- Automatic reconnection on failure
- Configurable retry intervals
- Graceful shutdown support

## Documentation Structure

For detailed information about each connection module, see:

- [Architecture](./02-architecture.md) - Core design patterns
- [RabbitMQ](./03-rabbitmq.md) - Message broker
- [PostgreSQL](./04-postgresql.md) - Relational database
- [Redis](./05-redis.md) - In-memory cache
- [MongoDB](./06-mongodb.md) - NoSQL database
- [InfluxDB](./07-influxdb.md) - Time-series database
- [MQTT](./08-mqtt.md) - IoT messaging
- [Kafka](./09-kafka.md) - Message streaming
- [Citus](./10-citus.md) - Distributed PostgreSQL
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Connection monitoring
- [Best Practices](./13-best-practices.md) - Usage guidelines

## License

This library is licensed under the MIT License.

Copyright © PT Sinergi Dimensi Informatika 2025
