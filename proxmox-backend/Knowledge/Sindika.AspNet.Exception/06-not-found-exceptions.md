# Not Found Exceptions (HTTP 404)

Not Found exceptions indicate that the requested resource could not be found on the server.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.NotFound;
```

---

## NotFoundException

The primary exception for indicating that a resource was not found.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.NotFound
{
    public class NotFoundException : BaseException
    {
        public NotFoundException(string code, string message)
            : base(HttpStatusCode.NotFound, code, message)
        {
        }

        public NotFoundException(string message)
            : base(HttpStatusCode.NotFound, "ERR-RES-404", message)
        {
        }
    }
}
```

### Properties

| Property               | Value         |
| ---------------------- | ------------- |
| **Default Error Code** | `ERR-RES-404` |
| **HTTP Status**        | 404 Not Found |

### Constructors

#### Constructor with Custom Code

```csharp
public NotFoundException(string code, string message)
```

Use when you need a specific error code for different resource types.

```csharp
throw new NotFoundException("ERR-USER-404", "User not found");
throw new NotFoundException("ERR-ORDER-404", "Order not found");
throw new NotFoundException("ERR-PRODUCT-404", "Product not found");
```

#### Constructor with Message Only

```csharp
public NotFoundException(string message)
```

Uses the default error code `ERR-RES-404`. Convenient for general resource not found scenarios.

```csharp
throw new NotFoundException("The requested resource was not found");
throw new NotFoundException($"User with ID {userId} not found");
```

---

## Usage Examples

### Basic Usage

```csharp
using Sindika.AspNet.Exceptions.NotFound;

public async Task<User> GetUserByIdAsync(int id)
{
    var user = await _context.Users.FindAsync(id);

    if (user == null)
    {
        throw new NotFoundException($"User with ID {id} not found");
    }

    return user;
}
```

### Repository Pattern

```csharp
using Sindika.AspNet.Exceptions.NotFound;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User> GetByIdAsync(Guid id)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id);

        return user ?? throw new NotFoundException($"User {id} not found");
    }

    public async Task<User> GetByEmailAsync(string email)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        return user ?? throw new NotFoundException($"User with email '{email}' not found");
    }

    public async Task<User> GetByUsernameAsync(string username)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);

        return user ?? throw new NotFoundException("ERR-USER-404", $"User '{username}' not found");
    }
}
```

### Service Layer Usage

```csharp
using Sindika.AspNet.Exceptions.NotFound;

public class OrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;

    public async Task<Order> GetOrderAsync(Guid orderId)
    {
        var order = await _orderRepository.FindByIdAsync(orderId);

        if (order == null)
        {
            throw new NotFoundException($"Order {orderId} does not exist");
        }

        return order;
    }

    public async Task AddItemToOrderAsync(Guid orderId, Guid productId, int quantity)
    {
        var order = await GetOrderAsync(orderId); // Throws NotFoundException if not found

        var product = await _productRepository.FindByIdAsync(productId);
        if (product == null)
        {
            throw new NotFoundException($"Product {productId} not found");
        }

        order.AddItem(product, quantity);
        await _orderRepository.UpdateAsync(order);
    }
}
```

### Controller Usage

```csharp
using Sindika.AspNet.Exceptions.NotFound;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> GetUser(Guid id)
    {
        // NotFoundException is thrown by service if user not found
        // Global exception handler converts it to 404 response
        var user = await _userService.GetByIdAsync(id);
        return Ok(MapToDto(user));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUser(Guid id, UpdateUserRequest request)
    {
        var user = await _userService.GetByIdAsync(id); // Throws if not found
        await _userService.UpdateAsync(user, request);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var user = await _userService.GetByIdAsync(id); // Throws if not found
        await _userService.DeleteAsync(user);
        return NoContent();
    }
}
```

---

## Extension Methods Pattern

Create extension methods for cleaner code:

```csharp
using Sindika.AspNet.Exceptions.NotFound;

public static class QueryableExtensions
{
    public static async Task<T> FirstOrNotFoundAsync<T>(
        this IQueryable<T> query,
        string notFoundMessage) where T : class
    {
        var result = await query.FirstOrDefaultAsync();
        return result ?? throw new NotFoundException(notFoundMessage);
    }

    public static async Task<T> FirstOrNotFoundAsync<T>(
        this IQueryable<T> query,
        Expression<Func<T, bool>> predicate,
        string notFoundMessage) where T : class
    {
        var result = await query.FirstOrDefaultAsync(predicate);
        return result ?? throw new NotFoundException(notFoundMessage);
    }

    public static async Task<T> SingleOrNotFoundAsync<T>(
        this IQueryable<T> query,
        Expression<Func<T, bool>> predicate,
        string notFoundMessage) where T : class
    {
        var result = await query.SingleOrDefaultAsync(predicate);
        return result ?? throw new NotFoundException(notFoundMessage);
    }
}
```

**Usage:**

```csharp
public async Task<User> GetUserAsync(Guid id)
{
    return await _context.Users
        .Where(u => u.IsActive)
        .FirstOrNotFoundAsync(u => u.Id == id, $"Active user {id} not found");
}
```

---

## Generic Repository Pattern

```csharp
using Sindika.AspNet.Exceptions.NotFound;

public class GenericRepository<T> : IRepository<T> where T : class, IEntity
{
    protected readonly DbContext _context;
    protected readonly DbSet<T> _dbSet;
    private readonly string _entityName;

    public GenericRepository(DbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
        _entityName = typeof(T).Name;
    }

    public async Task<T> GetByIdAsync(Guid id)
    {
        var entity = await _dbSet.FindAsync(id);

        if (entity == null)
        {
            throw new NotFoundException($"{_entityName} with ID {id} not found");
        }

        return entity;
    }

    public async Task<T> GetByIdOrDefaultAsync(Guid id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await GetByIdAsync(id); // Throws NotFoundException if not found
        _dbSet.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
```

---

## Error Code Summary

| Error Code    | Exception Class     | Description                       |
| ------------- | ------------------- | --------------------------------- |
| `ERR-RES-404` | `NotFoundException` | Resource not found (default code) |

---

## Best Practices

### 1. Be Specific in Messages

```csharp
// Good: Specific and helpful
throw new NotFoundException($"User with ID '{userId}' not found in the system");
throw new NotFoundException($"Order #{orderNumber} does not exist");
throw new NotFoundException($"Product SKU '{sku}' not found in catalog");

// Less helpful: Generic message
throw new NotFoundException("Not found");
throw new NotFoundException("Resource not found");
```

### 2. Include Identifiers

```csharp
// Include the ID or identifier that was searched for
throw new NotFoundException($"Invoice {invoiceId} not found for customer {customerId}");
```

### 3. Consider Security

In some cases, revealing that a resource exists (but is forbidden) vs doesn't exist can be a security concern. Consider returning 404 for forbidden resources:

```csharp
public async Task<Document> GetDocumentAsync(Guid documentId, Guid userId)
{
    var document = await _repository.FindByIdAsync(documentId);

    // Return 404 for both "not found" and "not authorized"
    // to avoid revealing document existence
    if (document == null || document.OwnerId != userId)
    {
        throw new NotFoundException($"Document {documentId} not found");
    }

    return document;
}
```

### 4. Use Custom Error Codes for Different Resources

```csharp
public static class ErrorCodes
{
    public const string UserNotFound = "ERR-USER-404";
    public const string OrderNotFound = "ERR-ORDER-404";
    public const string ProductNotFound = "ERR-PRODUCT-404";
    public const string DocumentNotFound = "ERR-DOC-404";
}

// Usage
throw new NotFoundException(ErrorCodes.UserNotFound, $"User {id} not found");
throw new NotFoundException(ErrorCodes.OrderNotFound, $"Order {id} not found");
```

### 5. Log Not Found Attempts

```csharp
public async Task<T> GetByIdAsync<T>(Guid id) where T : class
{
    var entity = await _context.Set<T>().FindAsync(id);

    if (entity == null)
    {
        _logger.LogInformation(
            "{EntityType} with ID {Id} not found",
            typeof(T).Name,
            id);

        throw new NotFoundException($"{typeof(T).Name} {id} not found");
    }

    return entity;
}
```
