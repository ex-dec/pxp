# Request and Response Patterns

## Introduction

The boilerplate uses standardized request and response types from `Sindika.AspNet.RequestResponse` to ensure consistent API contracts across all endpoints. This document covers the `BaseRequest<T>`, `BaseResponse<TData, TInfo>`, `PaginationQuery`, `PaginationResponse<T>`, and `ResponseHelper` utilities.

---

## BaseRequest\<T\>

All request bodies are wrapped in `BaseRequest<T>`:

```csharp
public class BaseRequest<T>
{
    public T Data { get; set; }
    public RequestOptions? Options { get; set; }
}

public class RequestOptions
{
    public bool RollbackOnFailure { get; set; } = false;
}
```

### JSON Format

```json
{
  "Data": {
    "Name": "Product A",
    "Code": "product_a",
    "Description": "A sample product"
  },
  "Options": {
    "RollbackOnFailure": true
  }
}
```

### Usage in Controllers

```csharp
[HttpPost]
public async Task<IActionResult> Create(
    [FromBody] BaseRequest<ProductRequest> request)
{
    var param = request.Data.Adapt<ProductParam>();
    // request.Data contains the typed request model
    // request.Options?.RollbackOnFailure is parsed by TransactionOptionMiddleware
}
```

### When to Use

- **POST create endpoints** — `BaseRequest<CreateProductRequest>`
- **PUT update endpoints** — `BaseRequest<UpdateProductRequest>`
- **POST pagination endpoints** — `BaseRequest<PaginationQuery>`

### When NOT to Use

- **GET endpoints** — Use `[FromRoute]` or `[FromQuery]` parameters instead
- **DELETE endpoints** — Use `[FromRoute] Guid id`
- **File upload endpoints** — Use `[FromForm]`

---

## PaginationQuery

Used for paginated list requests:

```csharp
public class PaginationQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? Search { get; set; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; } = "asc";
    public List<FilterItem>? Filters { get; set; }
}
```

### JSON Format

```json
{
  "Data": {
    "Page": 1,
    "PageSize": 10,
    "Search": "keyword",
    "SortBy": "name",
    "SortDirection": "asc",
    "Filters": [
      {
        "Field": "status",
        "Operator": "eq",
        "Value": "active"
      }
    ]
  }
}
```

### Pagination Endpoint Pattern

```csharp
[Event("view")]
[HttpPost("pagination")]
public async Task<IActionResult> GetPagination(
    [FromBody] BaseRequest<PaginationQuery> request)
{
    var response = await _service.GetPaginationAsync(request.Data);
    return Ok(ResponseHelper.Success<object>(
        response, "Get paginated successfully",
        _service.GetInfo()));
}
```

---

## ResponseHelper

The `ResponseHelper` class provides static methods for creating standardized responses:

### Success Response

```csharp
ResponseHelper.Success<T>(data, message)
ResponseHelper.Success<T>(data, message, info)
ResponseHelper.Success<T>(data, message, info, meta)
```

**Output:**

```json
{
    "success": true,
    "code": "200",
    "message": "Get data successfully",
    "data": { ... },
    "info": { ... }
}
```

### Error Response

```csharp
ResponseHelper.Error<TData, TError>(data, code, message)
```

**Output:**

```json
{
    "success": false,
    "code": "ERR-004-BADREQUEST",
    "message": "Validation failed",
    "data": null,
    "error": { ... }
}
```

---

## PaginationResponse\<T\>

The response for paginated endpoints:

```json
{
    "success": true,
    "code": "200",
    "message": "Get paginated successfully",
    "data": {
        "items": [
            { "id": "...", "name": "Item 1", ... },
            { "id": "...", "name": "Item 2", ... }
        ],
        "totalCount": 50,
        "page": 1,
        "pageSize": 10,
        "totalPages": 5
    },
    "info": {
        "records": [...],
        "operation": "GET"
    }
}
```

---

## PaginationBaseItem

All pagination DTOs must inherit from `PaginationBaseItem`:

```csharp
using Sindika.AspNet.Response;

public class ProductPaginationDTO : PaginationBaseItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    // ... other list-view fields ...
}
```

This base class is required by the `BaseRepository` query builder for proper pagination result mapping.

---

## Service Info Response

The `GetInfo()` method on services returns metadata about the operation:

```csharp
var info = _service.GetInfo();
```

Returns an object containing:

- `records` — List of entity IDs that were processed
- `operation` — Type of operation performed (e.g., `"GET"`, `"UPSERT"`)

This metadata is included in the API response via:

```csharp
ResponseHelper.Success<object>(data, "message", _service.GetInfo())
```

---

## Controller Response Patterns

### Create Endpoint

```csharp
[HttpPost]
public async Task<IActionResult> Create(
    [FromBody] BaseRequest<ProductRequest> request)
{
    var param = request.Data.Adapt<ProductParam>();
    param.CreatedBy = Name;
    var response = await _service.CreateAsync(param);
    return Ok(ResponseHelper.Success<object>(
        response, "Create data successfully",
        _service.GetInfo()));
}
```

**Response:** Returns the created entity's `Guid` ID.

### Get by ID Endpoint

```csharp
[HttpGet("{id}")]
public async Task<IActionResult> GetById([FromRoute] Guid id)
{
    var response = await _service.GetAsync(id);
    return Ok(ResponseHelper.Success<object>(
        response, "Get data successfully",
        _service.GetInfo()));
}
```

**Response:** Returns the full detail DTO.

### Update Endpoint

```csharp
[HttpPut("{id}")]
public async Task<IActionResult> Update(
    [FromRoute] Guid id,
    [FromBody] BaseRequest<ProductRequest> request)
{
    var param = request.Data.Adapt<ProductParam>();
    param.UpdatedBy = Name;
    var response = await _service.UpdateAsync(param, id);
    return Ok(ResponseHelper.Success<object>(
        response, "Update data successfully",
        _service.GetInfo()));
}
```

**Response:** Returns the updated entity's `Guid` ID.

### Delete Endpoint

```csharp
[HttpDelete("{id}")]
public async Task<IActionResult> Delete([FromRoute] Guid id)
{
    var response = await _service.DeleteAsync(id);
    return Ok(ResponseHelper.Success<object>(
        response, "Delete data successfully",
        _service.GetInfo()));
}
```

**Response:** Returns the deleted entity's `Guid` ID.

### Pagination Endpoint

```csharp
[HttpPost("pagination")]
public async Task<IActionResult> GetPagination(
    [FromBody] BaseRequest<PaginationQuery> request)
{
    var response = await _service.GetPaginationAsync(request.Data);
    return Ok(ResponseHelper.Success<object>(
        response, "Get paginated successfully",
        _service.GetInfo()));
}
```

**Response:** Returns `PaginationResponse<T>` with items, page info, and total count.
