# Authorization Service

The `AuthorizationService` provides role-based access control by checking permissions stored in Redis cache.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Interfaces;
using Sindika.AspNet.Authentication.Services;
```

## Interface

```csharp
public interface IAuthorizationService
{
    /// <summary>
    /// Check if a role has access to a specific page and event
    /// </summary>
    /// <param name="role">Role code to check</param>
    /// <param name="page">Page code (optional)</param>
    /// <param name="evnt">Event code (optional)</param>
    /// <returns>True if access is granted</returns>
    Task<bool> HasRoleAccessAsync(string role, string? page = null, string? evnt = null);
}
```

## Service Implementation

```csharp
public class AuthorizationService : IAuthorizationService
{
    private readonly IConfiguration _configuration;
    private readonly ICacheService _cacheService;
    private readonly ILogger<AuthorizationService> _logger;

    public AuthorizationService(
        IConfiguration configuration,
        ILogger<AuthorizationService> logger,
        ICacheService cacheService)
    {
        _configuration = configuration;
        _logger = logger;
        _cacheService = cacheService;
    }

    public async Task<bool> HasRoleAccessAsync(
        string role,
        string? page = null,
        string? evnt = null)
    {
        if (string.IsNullOrEmpty(page) || string.IsNullOrEmpty(evnt))
            return false;

        string redisKey = $"Sindika:Authentication:Role:{role}";
        string field = $"{page}:{evnt}";

        if (!await _cacheService.IsExistHashAsync(redisKey, field))
        {
            _logger.LogWarning(
                "Role '{Role}' does not have access to Page '{Page}' and Event '{Event}'",
                role, page, evnt);
            return false;
        }

        return true;
    }
}
```

## Redis Cache Structure

The authorization system uses Redis hashes to store role permissions:

### Key Format

```
Sindika:Authentication:Role:{ROLE_CODE}
```

### Field Format

```
{PAGE_CODE}:{EVENT_CODE}
```

### Value

```
"1" (presence indicates permission granted)
```

### Example Redis Data

```redis
HSET Sindika:Authentication:Role:ADMIN PRODUCTS:VIEW "1"
HSET Sindika:Authentication:Role:ADMIN PRODUCTS:INSERT "1"
HSET Sindika:Authentication:Role:ADMIN PRODUCTS:UPDATE "1"
HSET Sindika:Authentication:Role:ADMIN PRODUCTS:DELETE "1"

HSET Sindika:Authentication:Role:USER PRODUCTS:VIEW "1"
# USER role cannot INSERT, UPDATE, or DELETE
```

Viewing permissions:

```redis
HGETALL Sindika:Authentication:Role:ADMIN
# Returns:
# PRODUCTS:VIEW -> "1"
# PRODUCTS:INSERT -> "1"
# PRODUCTS:UPDATE -> "1"
# PRODUCTS:DELETE -> "1"
```

## Service Registration

The service is registered via `AddDbAuthorization()`:

```csharp
// In AuthorizationExtensions.cs
services.AddScoped<IAuthorizationService, AuthorizationService>();
```

## Usage in Middleware

The `AuthorizationMiddleware` uses this service for Private scope endpoints:

```csharp
// From AuthorizationMiddleware.InvokeAsync()
if (isSuper == "False" &&
    !await authService.HasRoleAccessAsync(roleActive, pageName.ToUpper(), eventCode))
{
    throw new RoleBasedAccessDeniedException();
}
```

## Manual Permission Checking

You can also check permissions programmatically:

```csharp
[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IAuthorizationService _authService;

    public ProductsController(IAuthorizationService authService)
    {
        _authService = authService;
    }

    [HttpPost("bulk-action")]
    [ProtectedScope]
    public async Task<IActionResult> BulkAction([FromBody] BulkActionRequest request)
    {
        var activeRole = Request.Headers["X-Role-Active"].FirstOrDefault();

        if (string.IsNullOrEmpty(activeRole))
            return Unauthorized("Active role required");

        // Check multiple permissions
        var canView = await _authService.HasRoleAccessAsync(activeRole, "PRODUCTS", "view");
        var canUpdate = await _authService.HasRoleAccessAsync(activeRole, "PRODUCTS", "update");
        var canDelete = await _authService.HasRoleAccessAsync(activeRole, "PRODUCTS", "delete");

        var results = new List<object>();

        foreach (var action in request.Actions)
        {
            switch (action.Type)
            {
                case "update" when canUpdate:
                    // Perform update
                    results.Add(new { action.Id, status = "updated" });
                    break;

                case "delete" when canDelete:
                    // Perform delete
                    results.Add(new { action.Id, status = "deleted" });
                    break;

                default:
                    results.Add(new { action.Id, status = "forbidden" });
                    break;
            }
        }

        return Ok(results);
    }
}
```

## Permission Check Flow

```
┌─────────────────────────────────────────────────────────────┐
│              HasRoleAccessAsync(role, page, event)          │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │  page or event is null/empty? │
              └───────────────────────────────┘
                      │              │
                     Yes             No
                      │              │
                      ▼              ▼
               ┌───────────┐  ┌─────────────────────┐
               │ Return    │  │ Build Redis Key     │
               │ false     │  │ & Field             │
               └───────────┘  └─────────────────────┘
                                       │
                                       ▼
                            ┌─────────────────────┐
                            │ Check Redis Hash    │
                            │ IsExistHashAsync()  │
                            └─────────────────────┘
                                       │
                            ┌──────────┴──────────┐
                            │                     │
                         Exists              Not Exists
                            │                     │
                            ▼                     ▼
                     ┌───────────┐        ┌────────────┐
                     │ Return    │        │ Log Warning│
                     │ true      │        │ Return     │
                     └───────────┘        │ false      │
                                          └────────────┘
```

## ICacheService Dependency

The authorization service depends on `ICacheService` from `Sindika.AspNet.Common`:

```csharp
public interface ICacheService
{
    Task<bool> IsExistHashAsync(string key, string field);
    Task HashSetBatchAsync(string key, Dictionary<string, string> data);
    Task HashRemoveAsync(string key, string pattern);
    // ... other methods
}
```

## Logging

The service logs warnings when access is denied:

```
warn: AuthorizationService
      Role 'USER' does not have access to Page 'PRODUCTS' and Event 'DELETE' in Redis Cache.
```

## Best Practices

### 1. Always Normalize Page/Event Codes

```csharp
// The middleware normalizes codes to uppercase
string pageName = pageAttribute?.Name.ToUpper() ?? "";
string eventCode = eventAttribute?.Code.ToLower() ?? ""; // Note: events are lowercase
```

### 2. Cache Synchronization

Ensure cache is synchronized when permissions change:

```csharp
public class RoleService
{
    private readonly ISynchronizeCache _syncCache;

    public async Task UpdateRolePermissions(Guid roleId, List<Permission> permissions)
    {
        // 1. Update database
        await _repository.UpdatePermissionsAsync(roleId, permissions);

        // 2. Regenerate cache for affected roles
        var roleCode = await _repository.GetRoleCodeAsync(roleId);
        await _syncCache.GenerateRoleKeys(new HashSet<string> { roleCode });
    }
}
```

### 3. Handle Super Users

Super users bypass authorization checks entirely:

```csharp
var isSuper = User.FindFirst("is_super")?.Value;
if (isSuper == "True")
{
    // Super user - bypass all permission checks
    return true;
}
```

## Related Documentation

- [Cache Synchronization](09-cache-synchronization.md) - Building permission cache
- [Middlewares](04-middlewares.md) - Authorization middleware usage
- [Attributes](03-attributes.md) - Page and Event attributes
