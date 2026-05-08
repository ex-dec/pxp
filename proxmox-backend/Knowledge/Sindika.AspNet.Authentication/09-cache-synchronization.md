# Cache Synchronization

The `SynchronizeCache` service manages the Redis cache for role-based permissions, building and clearing the cache as needed.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Interfaces;
using Sindika.AspNet.Authentication.Services;
```

## Interface

```csharp
public interface ISynchronizeCache
{
    /// <summary>
    /// Clear permission cache keys for specified roles (or all roles)
    /// </summary>
    /// <param name="roleCodes">Optional set of role codes to clear. If null, clears all.</param>
    Task ClearKeys(HashSet<string>? roleCodes = null);

    /// <summary>
    /// Generate/rebuild permission cache keys for specified roles (or all roles)
    /// </summary>
    /// <param name="roleCodes">Optional set of role codes to generate. If null, generates all.</param>
    Task GenerateRoleKeys(HashSet<string>? roleCodes = null);
}
```

## Service Implementation

```csharp
public class SynchronizeCache<TContext> : ISynchronizeCache
    where TContext : AuthContext
{
    private readonly ICacheService _cacheService;
    private readonly IUnitOfWork<TContext> _unitOfWork;
    private readonly AuthContext _context;
    private readonly ILogger<SynchronizeCache<TContext>> _logger;

    public SynchronizeCache(
        ICacheService cacheService,
        IUnitOfWork<TContext> unitOfWork,
        ILogger<SynchronizeCache<TContext>> logger)
    {
        _cacheService = cacheService;
        _unitOfWork = unitOfWork;
        _context = _unitOfWork.GetContext();
        _logger = logger;
    }
}
```

## Service Registration

Register the service with your custom context:

```csharp
// In Program.cs
builder.Services.AddScoped<ISynchronizeCache, SynchronizeCache<MyAppContext>>();
```

## Permission Data Model

The cache is built from these entity relationships:

```
Role
  └── RoleProfile (many)
        └── Profile
              └── ProfilePageEvent (many)
                    ├── Page → Code
                    └── Event → Code
```

## ClearKeys Method

Removes permission cache entries from Redis.

### Clear All Roles

```csharp
await _syncCache.ClearKeys();
```

### Clear Specific Roles

```csharp
var rolesToClear = new HashSet<string> { "ADMIN", "MANAGER" };
await _syncCache.ClearKeys(rolesToClear);
```

### Implementation Details

```csharp
public async Task ClearKeys(HashSet<string>? roleCodes = null)
{
    var roleQueries = _context.Roles.Where(c => c.IsActive);

    if (roleCodes != null && roleCodes.Any())
    {
        roleQueries = roleQueries.Where(c => roleCodes.Contains(c.Code));
    }

    var roles = await roleQueries.ToListAsync();
    var redisTasks = new List<Task>();

    foreach (var role in roles)
    {
        string redisKey = $"Sindika:Authentication:Role:{role.Code}";
        redisTasks.Add(_cacheService.HashRemoveAsync(redisKey, "*"));
    }

    await Task.WhenAll(redisTasks);
}
```

## GenerateRoleKeys Method

Builds the permission cache from database data.

### Generate for All Roles

```csharp
await _syncCache.GenerateRoleKeys();
```

### Generate for Specific Roles

```csharp
var rolesToGenerate = new HashSet<string> { "ADMIN", "MANAGER" };
await _syncCache.GenerateRoleKeys(rolesToGenerate);
```

### Generated Cache Structure

For each role, a Redis hash is created:

```
Key: Sindika:Authentication:Role:ADMIN
Fields:
  PRODUCTS:VIEW -> "1"
  PRODUCTS:INSERT -> "1"
  PRODUCTS:UPDATE -> "1"
  PRODUCTS:DELETE -> "1"
  ORDERS:VIEW -> "1"
  ORDERS:UPDATE -> "1"
```

### Hidden Pages Handling

Pages marked with `IsHidden = true` grant automatic access to all roles:

```csharp
// Hidden pages are accessible by all authenticated roles
var hiddenPages = await _context.Pages
    .Where(x => x.IsActive && x.IsHidden)
    .ToListAsync();

// Get all events for hidden pages
var events = await _context.PageEvents
    .Include(x => x.Page)
    .Include(x => x.Event)
    .Where(x => x.IsActive && hiddenPagesIds.Contains(x.PageId))
    .ToListAsync();

// Add to every role's permission set
foreach (var role in roles)
{
    string redisKey = $"Sindika:Authentication:Role:{role.Code}";
    hiddenAccessData[redisKey] = baseAccessSet;
}
```

### Profile Permission Merging

When a role has multiple profiles, permissions are merged:

```csharp
var mergedPageEvents = new HashSet<(string PageCode, string EventCode)>();

foreach (var roleProfile in profiles)
{
    if (profilePageEventDict.TryGetValue(roleProfile.ProfileId, out var pageEvents))
    {
        mergedPageEvents.UnionWith(pageEvents);
    }
}
```

## Complete Synchronization Flow

```
┌─────────────────────────────────────────────────────────────┐
│                   GenerateRoleKeys()                         │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 1. Query Active Roles         │
              └───────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 2. Get Hidden Pages           │
              │    (IsHidden = true)          │
              └───────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 3. Build Base Access Set      │
              │    for Hidden Pages           │
              └───────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 4. Query RoleProfiles         │
              └───────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 5. Query ProfilePageEvents    │
              │    with Page and Event data   │
              └───────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 6. For Each Role:             │
              │    - Get assigned profiles    │
              │    - Merge profile permissions│
              │    - Add hidden page access   │
              │    - Build Redis hash data    │
              └───────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │ 7. Batch Set to Redis         │
              │    HashSetBatchAsync()        │
              └───────────────────────────────┘
```

## Usage Examples

### Initial Cache Build on Startup

```csharp
public class CacheInitializationService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CacheInitializationService> _logger;

    public CacheInitializationService(
        IServiceProvider serviceProvider,
        ILogger<CacheInitializationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var syncCache = scope.ServiceProvider.GetRequiredService<ISynchronizeCache>();

        _logger.LogInformation("Initializing permission cache...");

        await syncCache.ClearKeys();
        await syncCache.GenerateRoleKeys();

        _logger.LogInformation("Permission cache initialized successfully");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```

### Admin Endpoint for Cache Refresh

```csharp
[ApiController]
[Route("api/admin/cache")]
[Page(name: "Cache Management", description: "Manage permission cache")]
public class CacheController : ControllerBase
{
    private readonly ISynchronizeCache _syncCache;

    public CacheController(ISynchronizeCache syncCache)
    {
        _syncCache = syncCache;
    }

    /// <summary>
    /// Rebuild entire permission cache
    /// </summary>
    [HttpPost("rebuild")]
    [PrivateScope]
    [Event("update")]
    public async Task<IActionResult> RebuildCache()
    {
        await _syncCache.ClearKeys();
        await _syncCache.GenerateRoleKeys();

        return Ok(new { message = "Cache rebuilt successfully" });
    }

    /// <summary>
    /// Refresh cache for specific roles
    /// </summary>
    [HttpPost("refresh")]
    [PrivateScope]
    [Event("update")]
    public async Task<IActionResult> RefreshRoles([FromBody] List<string> roleCodes)
    {
        var roles = new HashSet<string>(roleCodes);

        await _syncCache.ClearKeys(roles);
        await _syncCache.GenerateRoleKeys(roles);

        return Ok(new {
            message = "Roles refreshed",
            roles = roleCodes
        });
    }
}
```

### Automatic Cache Update on Permission Change

```csharp
public class ProfileService
{
    private readonly AuthContext _context;
    private readonly ISynchronizeCache _syncCache;

    public ProfileService(AuthContext context, ISynchronizeCache syncCache)
    {
        _context = context;
        _syncCache = syncCache;
    }

    public async Task UpdateProfilePermissions(
        Guid profileId,
        List<ProfilePageEventDto> permissions)
    {
        // 1. Update database
        var existing = await _context.ProfilePageEvents
            .Where(p => p.ProfileId == profileId)
            .ToListAsync();

        _context.ProfilePageEvents.RemoveRange(existing);

        var newPermissions = permissions.Select(p => new ProfilePageEvent
        {
            ProfileId = profileId,
            PageId = p.PageId,
            EventId = p.EventId,
            IsActive = true
        });

        await _context.ProfilePageEvents.AddRangeAsync(newPermissions);
        await _context.SaveChangesAsync();

        // 2. Find affected roles
        var affectedRoles = await _context.RoleProfiles
            .Where(rp => rp.ProfileId == profileId && rp.IsActive)
            .Select(rp => rp.Role!.Code)
            .Distinct()
            .ToListAsync();

        // 3. Refresh cache for affected roles
        if (affectedRoles.Any())
        {
            var roleSet = new HashSet<string>(affectedRoles);
            await _syncCache.ClearKeys(roleSet);
            await _syncCache.GenerateRoleKeys(roleSet);
        }
    }
}
```

## Logging

The service provides detailed logging:

```
info: SynchronizeCache
      Starting GenerateRoleKeys for roles: ADMIN, MANAGER
      Found 2 active roles to process for cache generation.
      Found 3 hidden pages.
      Found 12 access data for hidden page with Redis key: Sindika:Authentication:Role:ADMIN.
      Processing role ADMIN...
      Found 2 profiles for role ADMIN, starting to merge page events.
      Merged 45 page events for role ADMIN.
      Setting cache for Redis key: Sindika:Authentication:Role:ADMIN with 57 items
      Completed GenerateRoleKeys operation.
```

## Best Practices

### 1. Clear Before Generate

Always clear before regenerating to ensure stale permissions are removed:

```csharp
await _syncCache.ClearKeys(roleCodes);
await _syncCache.GenerateRoleKeys(roleCodes);
```

### 2. Minimize Full Cache Rebuilds

For large systems, refresh only affected roles:

```csharp
// Good - targeted refresh
await _syncCache.GenerateRoleKeys(new HashSet<string> { "MANAGER" });

// Avoid - full rebuild on every change
await _syncCache.GenerateRoleKeys(); // All roles
```

### 3. Schedule Periodic Sync

Consider a background job for periodic cache validation:

```csharp
public class CacheSyncJob : IHostedService
{
    private Timer? _timer;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Run every 6 hours
        _timer = new Timer(SyncCache, null, TimeSpan.Zero, TimeSpan.FromHours(6));
        return Task.CompletedTask;
    }

    private async void SyncCache(object? state)
    {
        // Full cache rebuild
        await _syncCache.ClearKeys();
        await _syncCache.GenerateRoleKeys();
    }
}
```

## Related Documentation

- [Authorization Service](08-authorization-service.md) - How cache is used
- [Hosted Services](11-hosted-services.md) - Automatic page/event sync
- [AuthContext](02-auth-context.md) - Entity relationships
