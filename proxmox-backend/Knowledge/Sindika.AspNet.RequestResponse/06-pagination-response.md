# Pagination Response Models

This document provides documentation for pagination response classes in the `Sindika.AspNet.Response` namespace.

---

## PaginationResponse\<T\>

A response wrapper for paginated data that includes pagination metadata and items.

### Definition

```csharp
public class PaginationResponse<T>
{
    public required PaginationInfo Pagination { get; set; }

    public List<T> Items { get; set; } = new List<T>();
}
```

### Properties

| Property     | Type             | Required | Default    | Description         |
| ------------ | ---------------- | -------- | ---------- | ------------------- |
| `Pagination` | `PaginationInfo` | **Yes**  | -          | Pagination metadata |
| `Items`      | `List<T>`        | No       | Empty list | The paginated items |

### Type Parameter

- `T` - The type of items in the paginated list

### Usage Example

```csharp
var response = new PaginationResponse<ProductDto>
{
    Pagination = new PaginationInfo
    {
        Page = 1,
        PageSize = 10,
        TotalItems = 150,
        TotalPages = 15
    },
    Items = products.Select(p => new ProductDto
    {
        Id = p.Id,
        Name = p.Name,
        Price = p.Price
    }).ToList()
};
```

---

## PaginationInfo

Contains pagination metadata for paginated responses.

### Definition

```csharp
public class PaginationInfo
{
    public int Page { get; set; }

    public int PageSize { get; set; }

    public long TotalItems { get; set; }

    public int TotalPages { get; set; }
}
```

### Properties

| Property     | Type   | Description                     |
| ------------ | ------ | ------------------------------- |
| `Page`       | `int`  | Current page number (1-indexed) |
| `PageSize`   | `int`  | Number of items per page        |
| `TotalItems` | `long` | Total count of all items        |
| `TotalPages` | `int`  | Total number of pages           |

### JSON Structure

```json
{
  "page": 2,
  "pageSize": 10,
  "totalItems": 150,
  "totalPages": 15
}
```

### Calculating TotalPages

```csharp
var paginationInfo = new PaginationInfo
{
    Page = query.Pagination.Page,
    PageSize = query.Pagination.PageSize,
    TotalItems = totalCount,
    TotalPages = (int)Math.Ceiling(totalCount / (double)query.Pagination.PageSize)
};
```

---

## PaginationBaseItem

An abstract base class for items that need an index property for display purposes.

### Definition

```csharp
public abstract class PaginationBaseItem
{
    public int Index { get; set; }
}
```

### Properties

| Property | Type  | Description                                              |
| -------- | ----- | -------------------------------------------------------- |
| `Index`  | `int` | The display index of the item (useful for row numbering) |

### Usage Example

```csharp
// Define your DTO extending PaginationBaseItem
public class OrderListItemDto : PaginationBaseItem
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime OrderDate { get; set; }
}

// Calculate indexes when mapping
var items = orders
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .Select((order, index) => new OrderListItemDto
    {
        Index = ((page - 1) * pageSize) + index + 1,  // Calculate row number
        OrderId = order.Id,
        CustomerName = order.Customer.Name,
        TotalAmount = order.TotalAmount,
        OrderDate = order.CreatedAt
    })
    .ToList();
```

---

## Complete Integration Example

```csharp
[HttpPost("search")]
public async Task<IActionResult> SearchOrders([FromBody] PaginationQuery query)
{
    query.AddDefaultSort("CreatedAt", "desc");

    var queryable = _context.Orders.AsQueryable();

    // Apply search
    if (!string.IsNullOrEmpty(query.Search))
    {
        queryable = queryable.Where(o =>
            o.OrderNumber.Contains(query.Search) ||
            o.Customer.Name.Contains(query.Search));
    }

    // Get total count
    var totalItems = await queryable.CountAsync();

    // Apply pagination and mapping
    var page = query.Pagination.Page;
    var pageSize = query.Pagination.PageSize;

    var items = await queryable
        .OrderByDescending(o => o.CreatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select((o, idx) => new OrderListItemDto
        {
            Index = ((page - 1) * pageSize) + idx + 1,
            OrderId = o.Id,
            CustomerName = o.Customer.Name,
            TotalAmount = o.TotalAmount,
            OrderDate = o.CreatedAt
        })
        .ToListAsync();

    var result = new PaginationResponse<OrderListItemDto>
    {
        Pagination = new PaginationInfo
        {
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        },
        Items = items
    };

    return Ok(ResponseHelper.Success<PaginationResponse<OrderListItemDto>, object, object>(
        data: result,
        code: "SUC-ORD-001",
        message: "Orders retrieved successfully"
    ));
}
```

### JSON Response Example

```json
{
  "success": true,
  "code": "SUC-ORD-001",
  "message": "Orders retrieved successfully",
  "data": {
    "pagination": {
      "page": 2,
      "pageSize": 10,
      "totalItems": 150,
      "totalPages": 15
    },
    "items": [
      {
        "index": 11,
        "orderId": 1045,
        "customerName": "John Doe",
        "totalAmount": 299.99,
        "orderDate": "2025-02-09T10:30:00Z"
      },
      {
        "index": 12,
        "orderId": 1044,
        "customerName": "Jane Smith",
        "totalAmount": 149.5,
        "orderDate": "2025-02-09T09:15:00Z"
      }
    ]
  }
}
```
