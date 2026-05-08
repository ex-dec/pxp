# Hosted Services

The library includes background services that run on application startup for data seeding and automatic page/event synchronization.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Services;
```

---

## SeederService

Seeds initial data into the database on application startup.

### Class Definition

```csharp
public class SeederService : IHostedService
{
    public SeederService(
        IServiceProvider serviceProvider,
        ILogger<SeederService> logger)

    public async Task StartAsync(CancellationToken cancellationToken)
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```

### Seeded Data

#### Languages

| Id                                     | Code | Name      |
| -------------------------------------- | ---- | --------- |
| `d59d6f96-0389-4f82-bfe5-ef2f125c070f` | EN   | English   |
| `4f3152c7-c43c-4c58-b1e6-9f2e774d4207` | ID   | Indonesia |

#### Events

| Id                                     | Code    | Name    | IsDefault |
| -------------------------------------- | ------- | ------- | --------- |
| `dcababdf-526c-4ab9-b209-8b72a369e287` | menu    | Menu    | false     |
| `04ea462c-541e-41e8-9bcf-903b355cc06e` | view    | View    | true      |
| `f569826c-675a-4545-a79a-d03c4ab9725b` | insert  | Insert  | true      |
| `057fb6c2-ed81-4af8-afe3-efb151e6dd1e` | update  | Update  | true      |
| `6c6cbbda-6733-4fca-8c24-64ab8cb32b44` | upsert  | Upsert  | false     |
| `d272866f-6628-468e-a60e-e8213d75d837` | delete  | Delete  | true      |
| `a202d88d-d2ac-40b1-a00b-40d2b668ffcc` | history | History | false     |

#### Zones (Timezones)

The service seeds 280+ timezone definitions including:

| Example Zones                             |
| ----------------------------------------- |
| (UTC-12:00) International Date Line West  |
| (UTC-11:00) Coordinated Universal Time-11 |
| (UTC-10:00) Hawaii                        |
| (UTC-09:00) Alaska                        |
| (UTC) Coordinated Universal Time          |
| (UTC+07:00) Bangkok, Hanoi, Jakarta       |
| (UTC+09:00) Osaka, Sapporo, Tokyo         |
| ... and many more                         |

### Behavior

1. OnStartup: Creates a scope and gets `AuthContext`
2. For each data type (Languages, Events, Zones):
   - Query existing records by ID
   - Collect IDs that already exist
   - Filter out existing records from seed data
   - Insert only new records
3. SaveChanges once per data type

### Logging

```
info: SeederService
      Starting SeederService...
      Seeding 2 languages...
      Seeding 7 events...
      Seeding 280 zones...
      SeederService completed.
```

---

## PageEventHostedService

Automatically scans controllers for `PageAttribute` and `EventAttribute` to synchronize page and event metadata with the database.

### Class Definition

```csharp
public class PageEventHostedService : IHostedService
{
    public PageEventHostedService(
        IServiceProvider serviceProvider,
        ILogger<PageEventHostedService> logger)

    public async Task StartAsync(CancellationToken cancellationToken)
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```

### Controller Scanning

The service scans all loaded assemblies for:

1. **Classes with `PageAttribute`** - Controllers with page metadata
2. **Methods with `EventAttribute`** - Controller actions with event codes

### Scan Logic

```csharp
// Find all types with PageAttribute
var pageTypes = assemblies
    .SelectMany(a => a.GetTypes())
    .Where(t => t.GetCustomAttribute<PageAttribute>() != null);

foreach (var type in pageTypes)
{
    var pageAttr = type.GetCustomAttribute<PageAttribute>();

    // Create page code from controller name
    // "ProductsController" -> "PRODUCTS"
    var pageCode = type.Name
        .Replace("Controller", "")
        .ToUpper();

    // Scan methods for EventAttribute
    var methods = type.GetMethods()
        .Where(m => m.GetCustomAttribute<EventAttribute>() != null);
}
```

### Database Synchronization

#### Page Synchronization

For each controller with `PageAttribute`:

```csharp
// If page doesn't exist, create it
var page = new Page
{
    Id = Guid.NewGuid(),
    Code = pageCode,           // "PRODUCTS"
    Name = pageAttr.Name,      // "Product Management"
    Description = pageAttr.Description,
    ClassName = type.FullName, // "MyApp.Controllers.ProductsController"
    IsMenu = pageAttr.IsMenu,
    IsHidden = pageAttr.IsHidden,
    IsActive = true
};

// If page exists, update name/description/flags
existingPage.Name = pageAttr.Name;
existingPage.Description = pageAttr.Description;
existingPage.IsMenu = pageAttr.IsMenu;
existingPage.IsHidden = pageAttr.IsHidden;
```

#### PageEvent Synchronization

For each method with `EventAttribute`:

```csharp
// Find the event by code
var eventEntity = await context.Events
    .FirstOrDefaultAsync(e => e.Code == eventAttr.Code);

// Create PageEvent relationship
var pageEvent = new PageEvent
{
    Id = Guid.NewGuid(),
    PageId = page.Id,
    EventId = eventEntity.Id,
    HasEvent = true,
    IsActive = true
};
```

#### Default Events

Controller pages automatically get associations with default events (`IsDefault = true`):

- view
- insert
- update
- delete

### Example

Given this controller:

```csharp
[ApiController]
[Route("api/[controller]")]
[Page(name: "Product Management", description: "Manage products", isMenu: true)]
public class ProductsController : ControllerBase
{
    [HttpGet]
    [Event("view")]
    public IActionResult GetProducts() => Ok();

    [HttpPost]
    [Event("insert")]
    public IActionResult CreateProduct() => Ok();

    [HttpGet("{id}/audit")]
    [Event("history")]
    public IActionResult GetAudit() => Ok();
}
```

The service creates:

**Pages table:**
| Code | Name | ClassName | IsMenu |
|------|------|-----------|--------|
| PRODUCTS | Product Management | ProductsController | true |

**PageEvents table:**
| PageId | EventId (Code) | HasEvent |
|--------|----------------|----------|
| PRODUCTS | view | true |
| PRODUCTS | insert | true |
| PRODUCTS | update | true _(default)_ |
| PRODUCTS | delete | true _(default)_ |
| PRODUCTS | history | true |

### Logging

```
info: PageEventHostedService
      Starting PageEventHostedService...
      Scanning assemblies for PageAttribute...
      Found 15 controllers with PageAttribute.
      Processing controller: ProductsController
        - Page code: PRODUCTS
        - Found 5 events
      Processing controller: OrdersController
        - Page code: ORDERS
        - Found 4 events
      ...
      PageEventHostedService completed.
      Created 3 new pages, updated 12 existing pages.
      Created 25 new page events.
```

---

## Startup Order

The services run in registration order during `StartAsync`:

1. `SeederService` - Ensures base data exists
2. `PageEventHostedService` - Syncs controller metadata

This order is important because `PageEventHostedService` depends on Events being seeded.

## Service Registration

Both services are registered via `AddDbAuthorization()`:

```csharp
services.AddHostedService<SeederService>();
services.AddHostedService<PageEventHostedService>();
```

## Handling Deleted Controllers

> [!WARNING]
> The `PageEventHostedService` does NOT automatically delete pages when controllers are removed. Pages remain in the database but become orphaned.

To handle this, implement a cleanup strategy:

```csharp
public class PageCleanupService
{
    private readonly AuthContext _context;

    public async Task CleanupOrphanedPages()
    {
        // Get all controller class names
        var controllerTypes = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .Where(t => t.GetCustomAttribute<PageAttribute>() != null)
            .Select(t => t.FullName)
            .ToHashSet();

        // Find pages without matching controllers
        var orphanedPages = await _context.Pages
            .Where(p => !controllerTypes.Contains(p.ClassName))
            .ToListAsync();

        // Soft delete or mark as inactive
        foreach (var page in orphanedPages)
        {
            page.IsActive = false;
        }

        await _context.SaveChangesAsync();
    }
}
```

## Related Documentation

- [Attributes](03-attributes.md) - PageAttribute and EventAttribute
- [AuthContext](02-auth-context.md) - Page and Event entities
- [Extensions](10-extensions.md) - Service registration
