# API Reference

Complete alphabetical reference for all classes in the Sindika.AspNet.RequestResponse library.

---

## Namespace: Sindika.AspNet.Request

### BaseRequest\<T\>

Request wrapper with headers, data, and options.

| Property  | Type             | JSON      | Required |
| --------- | ---------------- | --------- | -------- |
| `Header`  | `HeaderRequest?` | `header`  | No       |
| `Data`    | `T`              | `data`    | Yes      |
| `Options` | `OptionRequest`  | `options` | No       |

---

### FilterOption

Filter condition with field, operator, and value.

| Property   | Type     | JSON       | Default |
| ---------- | -------- | ---------- | ------- |
| `Field`    | `string` | `field`    | `""`    |
| `Operator` | `string` | `operator` | `""`    |
| `Value`    | `string` | `value`    | `""`    |

---

### HeaderRequest

Request headers container.

| Property        | Type      | JSON            | Default |
| --------------- | --------- | --------------- | ------- |
| `Authorization` | `string?` | `Authorization` | `""`    |

---

### OptionRequest

Request behavior flags.

| Property            | Type   | JSON                | Default |
| ------------------- | ------ | ------------------- | ------- |
| `ShowError`         | `bool` | `showError`         | `true`  |
| `RollbackOnFailure` | `bool` | `rollbackOnFailure` | `true`  |
| `ShowInfo`          | `bool` | `showInfo`          | `false` |

---

### Pagination

Basic pagination settings.

| Property   | Type  | JSON       | Default |
| ---------- | ----- | ---------- | ------- |
| `Page`     | `int` | `page`     | 1       |
| `PageSize` | `int` | `pageSize` | 10      |

---

### PaginationQuery

Comprehensive query with filters, sorts, search, and pagination.

| Property     | Type                 | JSON         | Default              |
| ------------ | -------------------- | ------------ | -------------------- |
| `Filters`    | `List<FilterOption>` | `filter`     | `[]`                 |
| `Sorts`      | `List<SortOption>`   | `sort`       | `[]`                 |
| `Search`     | `string`             | `search`     | `""`                 |
| `Expression` | `string`             | `expression` | `""`                 |
| `Pagination` | `Pagination`         | `pagination` | Page=1, PageSize=100 |

**Methods:**

- `AddDefaultSort(string field, string direction)` - Adds default sort if none exists
- `DefaultQueryRequest(IBaseQueryRequest request)` - Creates query from base request

**Nested Interface: IBaseQueryRequest**

- `Start: long`
- `Limit: long`

---

### SingleUpsertRequest\<T\>

Key-value structure for upsert operations.

| Property | Type                         | JSON    | Default    |
| -------- | ---------------------------- | ------- | ---------- |
| `Key`    | `Dictionary<string, object>` | `key`   | `{}`       |
| `Value`  | `T`                          | `value` | `default!` |

---

### SortOption

Sort specification with field and direction.

| Property    | Type     | JSON        | Default |
| ----------- | -------- | ----------- | ------- |
| `Field`     | `string` | `field`     | `""`    |
| `Direction` | `string` | `direction` | `""`    |

---

## Namespace: Sindika.AspNet.Response

### ApiResponse\<T\>

Simplified response wrapper.

| Property  | Type     | Default |
| --------- | -------- | ------- |
| `Success` | `bool`   | `false` |
| `Message` | `string` | `""`    |
| `Data`    | `T?`     | `null`  |

---

### BaseResponse\<T, Y\>

Standard response structure for all API responses.

| Property  | Type                      | JSON      | Nullable |
| --------- | ------------------------- | --------- | -------- |
| `Success` | `bool`                    | `success` | No       |
| `Code`    | `string`                  | `code`    | No       |
| `Message` | `string`                  | `message` | No       |
| `Info`    | `InfoResponse?`           | `info`    | Yes      |
| `Data`    | `T?`                      | `data`    | Yes      |
| `Errors`  | `List<ErrorResponse<Y>>?` | `error`   | Yes      |

---

### ErrorDetailResponse

Container for form and field errors.

| Property      | Type                       | JSON          | Default |
| ------------- | -------------------------- | ------------- | ------- |
| `FormErrors`  | `List<FormErrorResponse>`  | `formErrors`  | `[]`    |
| `FieldErrors` | `List<FieldErrorResponse>` | `fieldErrors` | `[]`    |

---

### ErrorResponse\<T\>

Individual error entry wrapper.

| Property       | Type                   | JSON           |
| -------------- | ---------------------- | -------------- |
| `Data`         | `T?`                   | `data`         |
| `ErrorDetails` | `ErrorDetailResponse?` | `errorDetails` |

---

### FieldErrorResponse

Field-level validation error.

| Property  | Type     | JSON      | Default          |
| --------- | -------- | --------- | ---------------- |
| `Field`   | `string` | `field`   | `""`             |
| `Code`    | `string` | `code`    | `"ERR-INPT-007"` |
| `Message` | `string` | `message` | `""`             |

---

### FormErrorResponse

Form-level validation error affecting multiple fields.

| Property  | Type           | JSON      | Required | Default          |
| --------- | -------------- | --------- | -------- | ---------------- |
| `Code`    | `string`       | `code`    | No       | `"ERR-INPT-007"` |
| `Message` | `string`       | `message` | No       | `""`             |
| `Fields`  | `List<string>` | `fields`  | Yes      | -                |

---

### InfoResponse

Operation metadata for auditing and tracking.

| Property        | Type           | JSON            | Default |
| --------------- | -------------- | --------------- | ------- |
| `TransactionId` | `string`       | `transactionId` | `""`    |
| `Timestamp`     | `string`       | `timestamp`     | `""`    |
| `OperationType` | `string`       | `operationType` | `""`    |
| `RecordIds`     | `List<string>` | `recordIds`     | `[]`    |
| `ExecutedBy`    | `string`       | `executedBy`    | `""`    |
| `ExecutedTime`  | `string`       | `executedTime`  | `""`    |
| `ModuleName`    | `string`       | `moduleName`    | `""`    |
| `RecordCount`   | `int`          | `recordCount`   | `0`     |

---

### ItemCountResponse\<T\>

Count with items list.

| Property | Type      | Default |
| -------- | --------- | ------- |
| `Count`  | `long`    | `0`     |
| `Items`  | `List<T>` | `[]`    |

---

### PaginationBaseItem

Abstract base class for indexed pagination items.

| Property | Type  |
| -------- | ----- |
| `Index`  | `int` |

---

### PaginationInfo

Pagination metadata.

| Property     | Type   |
| ------------ | ------ |
| `Page`       | `int`  |
| `PageSize`   | `int`  |
| `TotalItems` | `long` |
| `TotalPages` | `int`  |

---

### PaginationResponse\<T\>

Paginated response with items.

| Property     | Type             | Required | Default |
| ------------ | ---------------- | -------- | ------- |
| `Pagination` | `PaginationInfo` | Yes      | -       |
| `Items`      | `List<T>`        | No       | `[]`    |

---

### ResponseHelper

Static helper class for creating responses.

**Methods:**

```csharp
// Full typed success response
static BaseResponse<T, Y?> Success<T, Y, U>(
    T data,
    string code,
    string message,
    InfoResponse? info = null,
    BaseRequest<U>? request = null)

// Simple success (default code: SUC-GEN-001)
static BaseResponse<object?, object?> Success<T>(
    object? data,
    string message,
    InfoResponse? info = null,
    BaseRequest<T>? request = null)

// Success with custom code
static BaseResponse<object?, object?> Success<T>(
    object? data,
    string code,
    string message,
    InfoResponse? info = null,
    BaseRequest<T>? request = null)

// Error response
static BaseResponse<T?, Y> Error<T, Y>(
    T? data,
    string code,
    string message,
    InfoResponse? info = null,
    List<ErrorResponse<Y>>? errors = null)
```

---

## Related Documentation

- [01-overview.md](./01-overview.md) - Getting started guide
- [02-request-models.md](./02-request-models.md) - Request models details
- [03-pagination-query.md](./03-pagination-query.md) - Pagination and query details
- [04-response-models.md](./04-response-models.md) - Response models details
- [05-error-handling.md](./05-error-handling.md) - Error handling patterns
- [06-pagination-response.md](./06-pagination-response.md) - Pagination response details
- [07-utilities.md](./07-utilities.md) - Utility classes and helpers
