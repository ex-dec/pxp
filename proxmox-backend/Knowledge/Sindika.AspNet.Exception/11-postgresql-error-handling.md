# PostgreSQL Error Handling

The library provides comprehensive PostgreSQL error code mapping, translating native PostgreSQL error codes into consistent application-level error codes with descriptive messages.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql;
```

---

## Components

### PostgresErrorDictionary

A simple class that represents a mapped PostgreSQL error.

```csharp
namespace Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql
{
    public class PostgresErrorDictionary
    {
        public string CustomErrorCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
```

---

### PostgresErrorMapping

A static class containing a dictionary of PostgreSQL error codes mapped to custom error codes and descriptions.

```csharp
namespace Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql
{
    public static class PostgresErrorMapping
    {
        public static readonly Dictionary<string, PostgresErrorDictionary> ErrorDictionary = new()
        {
            // Contains 60+ PostgreSQL error code mappings
        };
    }
}
```

---

### PostgresErrorMappingHelper

A helper class to retrieve error mappings by PostgreSQL error code.

```csharp
namespace Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql
{
    public static class PostgresErrorMappingHelper
    {
        public static PostgresErrorDictionary? GetErrorDictionary(string postgresErrorCode)
        {
            if (PostgresErrorMapping.ErrorDictionary.TryGetValue(postgresErrorCode, out var mapping))
            {
                return mapping;
            }

            return null;
        }
    }
}
```

---

### PostgresErrorException

An exception class for PostgreSQL-specific errors.

```csharp
namespace Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql
{
    public class PostgresErrorException : InternalServerErrorException
    {
        public PostgresErrorException(string customErrorCode, string description, string message)
            : base(customErrorCode, description, message)
        {
        }
    }
}
```

---

## Supported Error Codes

The library maps 60+ PostgreSQL error codes. Here are the key categories:

### Authentication & Connection Errors

| PostgreSQL Code | Custom Code  | Description                                                                       |
| --------------- | ------------ | --------------------------------------------------------------------------------- |
| `28P01`         | `ERR-DB-006` | Database authentication failed: Invalid database username or password.            |
| `3D000`         | `ERR-DB-022` | Database connection failed: Specified database does not exist or cannot be found. |
| `08000`         | `ERR-DB-044` | Connection Exception: A general connection exception has occurred.                |
| `08003`         | `ERR-DB-043` | Connection Does Not Exist: The connection does not exist or is no longer valid.   |
| `08006`         | `ERR-DB-045` | Connection Failure: Unable to establish a connection to the database.             |
| `57P01`         | `ERR-DB-024` | Admin shutdown: Database server was shut down by administrator.                   |
| `57P02`         | `ERR-DB-047` | Crash Shutdown: The database crashed while running.                               |
| `57P03`         | `ERR-DB-034` | Cannot connect now: Database is not accepting new connections at the moment.      |
| `57P04`         | `ERR-DB-050` | Database Dropped: The database was dropped unexpectedly.                          |

### Constraint Violations

| PostgreSQL Code | Custom Code  | Description                                                                  |
| --------------- | ------------ | ---------------------------------------------------------------------------- |
| `23503`         | `ERR-DB-005` | Foreign key violation: Referenced record does not exist or has been deleted. |
| `23505`         | `ERR-DB-004` | Unique constraint violation: Duplicate value found for a unique column.      |
| `23514`         | `ERR-DB-039` | Check Violation: A check constraint is violated.                             |
| `23P01`         | `ERR-DB-074` | Exclusion Violation: A constraint exclusion was violated.                    |

### Query & Syntax Errors

| PostgreSQL Code | Custom Code  | Description                                                                    |
| --------------- | ------------ | ------------------------------------------------------------------------------ |
| `42P09`         | `ERR-DB-025` | Ambiguous alias: Query contains ambiguous table alias definitions.             |
| `42702`         | `ERR-DB-026` | Ambiguous column: Query references a column that exists in multiple tables.    |
| `42725`         | `ERR-DB-027` | Ambiguous function: Multiple functions match the specified name and arguments. |
| `42701`         | `ERR-DB-061` | Duplicate Column: A duplicate column was specified in the query.               |
| `42712`         | `ERR-DB-060` | Duplicate Alias: A duplicate alias was found in the query.                     |
| `42846`         | `ERR-DB-033` | Type coercion error: Cannot coerce value to specified data type.               |
| `42804`         | `ERR-DB-051` | Datatype Mismatch: The data types are incompatible.                            |

### Transaction Errors

| PostgreSQL Code | Custom Code  | Description                                                              |
| --------------- | ------------ | ------------------------------------------------------------------------ |
| `25001`         | `ERR-DB-023` | Active SQL transaction error: Transaction already in progress.           |
| `25002`         | `ERR-DB-032` | Branch transaction error: Nested transaction already active.             |
| `40P01`         | `ERR-DB-053` | Deadlock Detected: A deadlock was detected during transaction execution. |

### Resource & Limit Errors

| PostgreSQL Code | Custom Code  | Description                                                           |
| --------------- | ------------ | --------------------------------------------------------------------- |
| `53100`         | `ERR-DB-058` | Disk Full: The disk space required for the operation is insufficient. |
| `53400`         | `ERR-DB-042` | Configuration Limit Exceeded: The configured limit has been exceeded. |

### Data Errors

| PostgreSQL Code | Custom Code  | Description                                                                  |
| --------------- | ------------ | ---------------------------------------------------------------------------- |
| `22000`         | `ERR-DB-049` | Data Exception: An error occurred related to data processing.                |
| `22008`         | `ERR-DB-052` | Datetime Field Overflow: The datetime value exceeds the allowable range.     |
| `22012`         | `ERR-DB-059` | Division By Zero: An attempt was made to divide by zero.                     |
| `22P01`         | `ERR-DB-092` | Floating Point Exception: A floating point exception occurred.               |
| `2202E`         | `ERR-DB-029` | Array subscript error: Invalid array index or out-of-bound subscript access. |

### Schema & Object Errors

| PostgreSQL Code | Custom Code  | Description                                                                           |
| --------------- | ------------ | ------------------------------------------------------------------------------------- |
| `42P03`         | `ERR-DB-062` | Duplicate Cursor: A duplicate cursor name was used.                                   |
| `42P04`         | `ERR-DB-063` | Duplicate Database: A duplicate database name was found.                              |
| `42P05`         | `ERR-DB-067` | Duplicate Prepared Statement: A prepared statement with the same name already exists. |
| `42P06`         | `ERR-DB-068` | Duplicate Schema: A schema with the same name already exists.                         |
| `42P07`         | `ERR-DB-069` | Duplicate Table: A table with the same name already exists.                           |
| `42723`         | `ERR-DB-065` | Duplicate Function: A function with the same name already exists.                     |
| `42710`         | `ERR-DB-066` | Duplicate Object: An object with the same name already exists.                        |

### Data Integrity Errors

| PostgreSQL Code | Custom Code  | Description                                                         |
| --------------- | ------------ | ------------------------------------------------------------------- |
| `XX001`         | `ERR-DB-048` | Data Corrupted: The data in the database is corrupted.              |
| `21000`         | `ERR-DB-036` | Cardinality violation: Query returned an unexpected number of rows. |

---

## Usage Examples

### Basic Usage with Npgsql

```csharp
using Npgsql;
using Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql;

public class PostgresRepository
{
    private readonly NpgsqlConnection _connection;

    public async Task<int> InsertUserAsync(User user)
    {
        try
        {
            var command = new NpgsqlCommand(
                "INSERT INTO users (email, username) VALUES (@email, @username) RETURNING id",
                _connection);

            command.Parameters.AddWithValue("email", user.Email);
            command.Parameters.AddWithValue("username", user.Username);

            return (int)await command.ExecuteScalarAsync();
        }
        catch (PostgresException ex)
        {
            HandlePostgresException(ex);
            throw;
        }
    }

    private void HandlePostgresException(PostgresException ex)
    {
        var mapping = PostgresErrorMappingHelper.GetErrorDictionary(ex.SqlState);

        if (mapping != null)
        {
            throw new PostgresErrorException(
                mapping.CustomErrorCode,
                mapping.Description,
                ex.Message);
        }

        // Fallback for unmapped errors
        throw new InternalServerErrorException(
            "ERR-DB-000",
            $"Database error: {ex.SqlState}",
            ex.Message);
    }
}
```

---

### Entity Framework Core Integration

```csharp
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql;
using Sindika.AspNet.Exceptions.BadRequest;

public class EfCoreExceptionHandler
{
    public void HandleDbUpdateException(DbUpdateException ex)
    {
        if (ex.InnerException is PostgresException postgresEx)
        {
            var mapping = PostgresErrorMappingHelper.GetErrorDictionary(postgresEx.SqlState);

            if (mapping != null)
            {
                // Some PostgreSQL errors should be mapped to BadRequest
                if (IsClientError(postgresEx.SqlState))
                {
                    throw new BadRequestException(
                        mapping.CustomErrorCode,
                        mapping.Description);
                }

                throw new PostgresErrorException(
                    mapping.CustomErrorCode,
                    mapping.Description,
                    postgresEx.Message);
            }
        }

        throw new InternalServerErrorException("Database operation failed");
    }

    private bool IsClientError(string sqlState)
    {
        // Constraint violations are typically client errors
        return sqlState.StartsWith("23"); // Integrity Constraint Violation class
    }
}
```

---

### Repository Base Class

```csharp
using Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql;
using Sindika.AspNet.Exceptions.BadRequest;

public abstract class PostgresRepositoryBase<T> where T : class
{
    protected readonly AppDbContext _context;
    protected readonly ILogger _logger;

    protected PostgresRepositoryBase(AppDbContext context, ILogger logger)
    {
        _context = context;
        _logger = logger;
    }

    protected async Task<TResult> ExecuteWithErrorHandlingAsync<TResult>(
        Func<Task<TResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx)
        {
            _logger.LogError(ex,
                "PostgreSQL error: SqlState={SqlState}, Message={Message}",
                pgEx.SqlState,
                pgEx.Message);

            throw TranslatePostgresException(pgEx);
        }
    }

    protected async Task ExecuteWithErrorHandlingAsync(Func<Task> operation)
    {
        await ExecuteWithErrorHandlingAsync(async () =>
        {
            await operation();
            return true;
        });
    }

    private Exception TranslatePostgresException(PostgresException ex)
    {
        var mapping = PostgresErrorMappingHelper.GetErrorDictionary(ex.SqlState);

        if (mapping == null)
        {
            return new InternalServerErrorException(
                "ERR-DB-UNKNOWN",
                "An unexpected database error occurred",
                ex.Message);
        }

        // Unique constraint violation -> Bad Request
        if (ex.SqlState == "23505")
        {
            var column = ExtractColumnFromConstraint(ex.ConstraintName);
            return new BadRequestException(
                mapping.CustomErrorCode,
                $"{column} already exists");
        }

        // Foreign key violation -> Bad Request
        if (ex.SqlState == "23503")
        {
            return new BadRequestException(
                mapping.CustomErrorCode,
                "Referenced entity does not exist");
        }

        // Check constraint violation -> Bad Request
        if (ex.SqlState == "23514")
        {
            return new BadRequestException(
                mapping.CustomErrorCode,
                "Data validation failed");
        }

        // Other errors -> Internal Server Error
        return new PostgresErrorException(
            mapping.CustomErrorCode,
            mapping.Description,
            ex.Message);
    }

    private string ExtractColumnFromConstraint(string? constraintName)
    {
        // Example: "users_email_key" -> "email"
        if (string.IsNullOrEmpty(constraintName))
            return "Value";

        var parts = constraintName.Split('_');
        return parts.Length >= 2 ? parts[1] : constraintName;
    }
}
```

---

### User-Friendly Error Messages

```csharp
public class UserFriendlyErrorMapper
{
    private readonly Dictionary<string, string> _friendlyMessages = new()
    {
        { "23505", "This {entity} already exists. Please use a different value." },
        { "23503", "The referenced {entity} does not exist or has been deleted." },
        { "23514", "The provided data does not meet the required constraints." },
        { "40P01", "A conflict occurred. Please try again." },
        { "53100", "The system is currently experiencing capacity issues. Please try again later." }
    };

    public string GetUserFriendlyMessage(string sqlState, string entityName = "record")
    {
        if (_friendlyMessages.TryGetValue(sqlState, out var template))
        {
            return template.Replace("{entity}", entityName);
        }

        var mapping = PostgresErrorMappingHelper.GetErrorDictionary(sqlState);
        return mapping?.Description ?? "An unexpected error occurred.";
    }
}
```

---

### Middleware for PostgreSQL Errors

```csharp
using Npgsql;
using Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql;

public class PostgresExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PostgresExceptionMiddleware> _logger;

    public PostgresExceptionMiddleware(
        RequestDelegate next,
        ILogger<PostgresExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (PostgresException ex)
        {
            _logger.LogError(ex,
                "Unhandled PostgreSQL exception: SqlState={SqlState}",
                ex.SqlState);

            var mapping = PostgresErrorMappingHelper.GetErrorDictionary(ex.SqlState);

            if (mapping != null)
            {
                throw new PostgresErrorException(
                    mapping.CustomErrorCode,
                    mapping.Description,
                    ex.Message);
            }

            throw new InternalServerErrorException("Database error occurred");
        }
    }
}
```

---

## Error Code Categories Reference

| Code Prefix   | Category                       |
| ------------- | ------------------------------ |
| `00xxx`       | Successful Completion          |
| `01xxx`       | Warning                        |
| `02xxx`       | No Data                        |
| `08xxx`       | Connection Exception           |
| `20xxx-21xxx` | Case/Cardinality Errors        |
| `22xxx`       | Data Exception                 |
| `23xxx`       | Integrity Constraint Violation |
| `25xxx`       | Transaction State Errors       |
| `28xxx`       | Authentication Errors          |
| `2Bxxx`       | Privilege Errors               |
| `38xxx-39xxx` | External Routine Errors        |
| `40xxx`       | Transaction Rollback           |
| `42xxx`       | Syntax/Schema Errors           |
| `53xxx`       | Insufficient Resources         |
| `55xxx`       | Object State Errors            |
| `57xxx`       | Operator Intervention          |
| `58xxx`       | System Errors                  |
| `HVxxx`       | Foreign Data Wrapper Errors    |
| `XXxxx`       | Internal Errors                |

---

## Best Practices

1. **Always handle PostgreSQL-specific exceptions** - Don't let raw `PostgresException` propagate to users.

2. **Map constraint violations to 400 errors** - They're usually caused by invalid user input.

3. **Log the original SqlState** - Essential for debugging database issues.

4. **Use meaningful error messages** - Translate technical database errors to user-friendly messages.

5. **Handle connection errors gracefully** - Provide retry mechanisms for transient failures.
