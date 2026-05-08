# Attributes

The library provides several attributes for controlling authentication and authorization behavior on controllers and actions.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Attributes;
```

## Scope Attributes

Scope attributes determine the authentication and authorization requirements for endpoints.

### PublicScopeAttribute

Marks an endpoint as publicly accessible without any authentication.

```csharp
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class PublicScopeAttribute : Attribute
```

**Behavior:**

- No authentication required
- No authorization checks performed
- Skipped by both `AuthenticationMiddleware` and `AuthorizationMiddleware`

**Usage:**

```csharp
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    [PublicScope]
    public IActionResult Check() => Ok(new { status = "healthy" });
}

// Or at controller level
[ApiController]
[Route("api/public")]
[PublicScope]
public class PublicDataController : ControllerBase
{
    [HttpGet("info")]
    public IActionResult GetPublicInfo() => Ok();
}
```

---

### ProtectedScopeAttribute

Marks an endpoint as requiring authentication but not role-based authorization.

```csharp
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class ProtectedScopeAttribute : Attribute
```

**Behavior:**

- Valid JWT token required in `Authorization` header
- Token is validated and `HttpContext.User` is populated
- No role permission checking performed

**Usage:**

```csharp
[HttpGet("profile")]
[ProtectedScope]
public IActionResult GetProfile()
{
    var userId = User.FindFirst("sub")?.Value;
    var userName = User.FindFirst("name")?.Value;
    return Ok(new { userId, userName });
}
```

---

### PrivateScopeAttribute

Marks an endpoint as requiring both authentication and role-based authorization.

```csharp
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class PrivateScopeAttribute : Attribute
```

**Behavior:**

- Valid JWT token required
- `X-Role-Active` header required specifying the active role
- Permission checked against Redis cache: `Sindika:Authentication:Role:{roleCode}`
- Permission key format: `{PAGE_CODE}:{EVENT_CODE}`
- Super users (`is_super: True` claim) bypass authorization checks

**Required Headers:**

| Header          | Description                          |
| --------------- | ------------------------------------ |
| `Authorization` | Bearer token (e.g., `Bearer eyJ...`) |
| `X-Role-Active` | Active role code (e.g., `ADMIN`)     |

**Usage:**

```csharp
[HttpPost]
[PrivateScope]
[Event("insert")]
public IActionResult CreateRecord([FromBody] CreateDto dto)
{
    // Only accessible if role has PRODUCTS:INSERT permission
    return Ok();
}
```

---

## Metadata Attributes

Metadata attributes provide information for automatic page/event registration.

### PageAttribute

Defines metadata for a controller (page) in the authorization system.

```csharp
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class PageAttribute : Attribute
{
    public string Name { get; set; }
    public string Description { get; set; }
    public bool IsMenu { get; set; } = false;
    public bool IsHidden { get; set; } = false;

    public PageAttribute(string name = "", string description = "", bool isMenu = false, bool isHidden = false)
}
```

**Properties:**

| Property      | Type     | Default | Description                                 |
| ------------- | -------- | ------- | ------------------------------------------- |
| `Name`        | `string` | `""`    | Display name for the page                   |
| `Description` | `string` | `""`    | Description of the page functionality       |
| `IsMenu`      | `bool`   | `false` | Whether this page should appear in menus    |
| `IsHidden`    | `bool`   | `false` | If true, all roles automatically get access |

**Auto-generated Values:**

- `Code` is derived from controller name (e.g., `ProductsController` → `PRODUCTS`)
- `ClassName` is set to the full controller class name

**Usage:**

```csharp
[ApiController]
[Route("api/[controller]")]
[Page(name: "Product Management", description: "Manage product catalog", isMenu: true)]
public class ProductsController : ControllerBase
{
    // Controller actions...
}

// Hidden page - all authenticated roles can access
[Page(name: "System Settings", description: "Internal settings", isHidden: true)]
public class SettingsController : ControllerBase
{
    // Actions here are accessible by all roles
}
```

---

### EventAttribute

Defines the event code for an action method.

```csharp
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class EventAttribute : Attribute
{
    public string Code { get; set; }

    public EventAttribute(string code)
}
```

**Standard Event Codes:**

| Code      | Name    | Typical Use                 |
| --------- | ------- | --------------------------- |
| `menu`    | Menu    | Access to page menu entry   |
| `view`    | View    | Read/list operations        |
| `insert`  | Insert  | Create operations           |
| `update`  | Update  | Modify operations           |
| `upsert`  | Upsert  | Create or update operations |
| `delete`  | Delete  | Remove operations           |
| `history` | History | View audit history          |

**Usage:**

```csharp
[ApiController]
[Route("api/[controller]")]
[Page(name: "Orders", description: "Order Management", isMenu: true)]
public class OrdersController : ControllerBase
{
    [HttpGet]
    [PrivateScope]
    [Event("view")]
    public IActionResult GetOrders() => Ok();

    [HttpGet("{id}")]
    [PrivateScope]
    [Event("view")]
    public IActionResult GetOrder(Guid id) => Ok();

    [HttpPost]
    [PrivateScope]
    [Event("insert")]
    public IActionResult CreateOrder([FromBody] OrderDto dto) => Ok();

    [HttpPut("{id}")]
    [PrivateScope]
    [Event("update")]
    public IActionResult UpdateOrder(Guid id, [FromBody] OrderDto dto) => Ok();

    [HttpDelete("{id}")]
    [PrivateScope]
    [Event("delete")]
    public IActionResult DeleteOrder(Guid id) => Ok();

    [HttpGet("{id}/history")]
    [PrivateScope]
    [Event("history")]
    public IActionResult GetOrderHistory(Guid id) => Ok();
}
```

## Permission Resolution

When a request hits a `PrivateScope` endpoint:

1. **Extract Page Code**: From `PageAttribute.Name` → normalized to uppercase, special characters removed
2. **Extract Event Code**: From `EventAttribute.Code`
3. **Get Active Role**: From `X-Role-Active` header
4. **Check Super User**: If `is_super` claim is `True`, skip authorization
5. **Check Redis Cache**: Look up key `Sindika:Authentication:Role:{role}` for field `{PAGE}:{EVENT}`

**Example Permission Check:**

```
Controller: ProductsController with [Page(name: "Products")]
Action: CreateProduct with [Event("insert")]
Header: X-Role-Active: MANAGER

Redis Key: Sindika:Authentication:Role:MANAGER
Redis Field: PRODUCTS:INSERT
```

## Complete Controller Example

```csharp
using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.Authentication.Attributes;

[ApiController]
[Route("api/[controller]")]
[Page(name: "Inventory", description: "Inventory Management System", isMenu: true)]
public class InventoryController : ControllerBase
{
    // Public - Anyone can check stock status
    [HttpGet("public/status")]
    [PublicScope]
    public IActionResult GetPublicStatus() => Ok(new { available = true });

    // Protected - Any authenticated user can see their inventory
    [HttpGet("my-items")]
    [ProtectedScope]
    public IActionResult GetMyItems()
    {
        var userId = User.FindFirst("sub")?.Value;
        return Ok(new { userId, items = Array.Empty<object>() });
    }

    // Private - Only users with INVENTORY:VIEW permission
    [HttpGet]
    [PrivateScope]
    [Event("view")]
    public IActionResult ListInventory() => Ok();

    // Private - Only users with INVENTORY:INSERT permission
    [HttpPost]
    [PrivateScope]
    [Event("insert")]
    public IActionResult AddItem([FromBody] object item) => Ok();

    // Private - Only users with INVENTORY:UPDATE permission
    [HttpPut("{id}")]
    [PrivateScope]
    [Event("update")]
    public IActionResult UpdateItem(Guid id, [FromBody] object item) => Ok();

    // Private - Only users with INVENTORY:DELETE permission
    [HttpDelete("{id}")]
    [PrivateScope]
    [Event("delete")]
    public IActionResult DeleteItem(Guid id) => Ok();
}
```

## Related Documentation

- [Middlewares](04-middlewares.md) - How attributes are processed
- [Authorization Service](08-authorization-service.md) - Permission checking logic
- [Hosted Services](11-hosted-services.md) - Automatic Page/Event registration
