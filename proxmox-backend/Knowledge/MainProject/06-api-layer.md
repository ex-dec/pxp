# API Layer

## Introduction

The API layer contains controllers, middlewares, and request models. Controllers serve as the entry point for HTTP requests, mapping them to service operations and returning standardized responses. The boilerplate provides `BaseController` for authenticated endpoints and follows strict conventions for routing, response formatting, and security attributes.

---

## Directory Structure

```
API/
├── Controllers/
│   ├── BaseController.cs             # Abstract base with auth helpers
│   ├── BaseUserTypeRoleController.cs # Generic user-type role management
│   ├── AuthController.cs            # SSO authentication endpoints
│   ├── FileController.cs            # File upload/download
│   └── ExampleController.cs         # Standard CRUD reference
├── Middlewares/
│   ├── EnabledBufferingMiddleware.cs
│   ├── GlobalExceptionMiddleware.cs
│   └── TransactionOptionMiddleware.cs
└── Models/
    ├── Example/
    │   └── ExampleRequest.cs
    ├── File/
    │   └── UploadFileRequest.cs
    └── {Feature}/
        └── {Action}Request.cs
```

---

## BaseController

The abstract `BaseController` provides common functionality for all authenticated controllers:

```csharp
[Controller]
public abstract class BaseController : ControllerBase
```

### Available Properties

| Property         | Type     | Source                         | Description                       |
| ---------------- | -------- | ------------------------------ | --------------------------------- |
| `Username`       | `string` | JWT claim `preferred_username` | Authenticated user's username     |
| `UserId`         | `Guid`   | JWT claim `user_id`            | Authenticated user's ID           |
| `Name`           | `string` | JWT claim `name`               | Authenticated user's display name |
| `Email`          | `string` | JWT claim `email`              | Authenticated user's email        |
| `AccessToken`    | `string` | `Authorization` header         | Raw JWT bearer token              |
| `RoleCodeActive` | `string` | `X-Role-Active` header         | Currently active role code        |
| `ApplicationId`  | `Guid`   | `X-Application-Active` header  | Currently active application ID   |

### `GetUserUserType` Method

```csharp
protected async Task<UserUserTypeDTO> GetUserUserType(IAuthService authService)
```

This method retrieves the user's `UserUserType` information based on `UserId` and `RoleCodeActive`. It is used in controllers that need to know the current user's type-specific context.

---

## Standard CRUD Controller

Here is the complete template for a standard CRUD controller:

```csharp
using Mapster;
using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.{AppCode}.API.Models.{Feature};
using Sindika.AspNet.{AppCode}.Application.DTOs.{Feature};
using Sindika.AspNet.{AppCode}.Application.Interfaces.Services;
using Sindika.AspNet.Authentication.Attributes;
using Sindika.AspNet.Request;
using Sindika.AspNet.Response;

namespace Sindika.AspNet.{AppCode}.API.Controllers
{
    [Page("{feature_code}", "{Feature Display Name}")]
    [PrivateScope]
    [ApiController]
    [Route("api/v1/{feature}")]
    public class {Feature}Controller : BaseController
    {
        private readonly IConfiguration _configuration;
        private readonly I{Feature}Service _{feature}Service;

        public {Feature}Controller(
            IConfiguration configuration,
            I{Feature}Service {feature}Service)
        {
            _configuration = configuration;
            _{feature}Service = {feature}Service;
        }

        [Event("view")]
        [HttpPost("pagination")]
        public async Task<IActionResult> GetPagination(
            [FromBody] BaseRequest<PaginationQuery> request)
        {
            var response = await _{feature}Service.GetPaginationAsync(request.Data);
            return Ok(ResponseHelper.Success<object>(
                response, "Get paginated successfully",
                _{feature}Service.GetInfo()));
        }

        [Event("view")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute] Guid id)
        {
            var response = await _{feature}Service.GetAsync(id);
            return Ok(ResponseHelper.Success<object>(
                response, "Get data successfully",
                _{feature}Service.GetInfo()));
        }

        [Event("upsert")]
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] BaseRequest<{Feature}Request> request)
        {
            var param = request.Data.Adapt<{Feature}Param>();
            param.CreatedBy = Name;
            var response = await _{feature}Service.CreateAsync(param);
            return Ok(ResponseHelper.Success<object>(
                response, "Create data successfully",
                _{feature}Service.GetInfo()));
        }

        [Event("upsert")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            [FromRoute] Guid id,
            [FromBody] BaseRequest<{Feature}Request> request)
        {
            var param = request.Data.Adapt<{Feature}Param>();
            param.UpdatedBy = Name;
            var response = await _{feature}Service.UpdateAsync(param, id);
            return Ok(ResponseHelper.Success<object>(
                response, "Update data successfully",
                _{feature}Service.GetInfo()));
        }

        [Event("delete")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute] Guid id)
        {
            var response = await _{feature}Service.DeleteAsync(id);
            return Ok(ResponseHelper.Success<object>(
                response, "Delete data successfully",
                _{feature}Service.GetInfo()));
        }
    }
}
```

---

## Routing Conventions

| Pattern                        | HTTP Method | Description    |
| ------------------------------ | ----------- | -------------- |
| `api/v1/{resource}`            | POST        | Create         |
| `api/v1/{resource}/{id}`       | GET         | Get by ID      |
| `api/v1/{resource}/{id}`       | PUT         | Update by ID   |
| `api/v1/{resource}/{id}`       | DELETE      | Delete by ID   |
| `api/v1/{resource}/pagination` | POST        | Paginated list |

> **Note:** The pagination endpoint uses **POST** (not GET) because pagination queries can include complex filtering and sorting configurations via `BaseRequest<PaginationQuery>`.

---

## Security Attributes

### `[Page("code", "Display Name")]`

Declares the page-level permission required by the controller. Used at the **controller class level**:

```csharp
[Page("example", "Example Management")]
```

- `code` — Unique page code registered in the database (used for RBAC lookup)
- `Display Name` — Human-readable name for admin panel display

### `[Event("action")]`

Declares the event-level permission required by the action method. Used at the **action method level**:

```csharp
[Event("view")]    // For read operations
[Event("upsert")]  // For create/update operations
[Event("delete")]  // For delete operations
```

### `[PrivateScope]`

Marks a controller or action as requiring authentication. Used at the **controller level** for authenticated controllers:

```csharp
[PrivateScope]
[ApiController]
[Route("api/v1/example")]
public class ExampleController : BaseController
```

### `[PublicScope]`

Marks a specific action as publicly accessible (no authentication required), even within a `[PrivateScope]` controller:

```csharp
[PublicScope]
[HttpGet("public-data")]
public IActionResult GetPublicData() { ... }
```

---

## Request Models

Request models define the shape of incoming API data and include validation attributes from `Sindika.AspNet.Validation`.

### Location

```
API/Models/{Feature}/{Action}Request.cs
```

### Example Request Model

```csharp
using Sindika.AspNet.Validation.Attributes;

namespace Sindika.AspNet.{AppCode}.API.Models.{Feature}
{
    public class {Feature}Request
    {
        [Mandatory]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Mandatory]
        [MaxLength(255)]
        [SnakeCase]
        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [PositiveNumber]
        public int Order { get; set; } = 0;
    }
}
```

### Validation Attributes

| Attribute          | Description                             |
| ------------------ | --------------------------------------- |
| `[Mandatory]`      | Field is required (non-null, non-empty) |
| `[MaxLength(n)]`   | Maximum string length                   |
| `[SnakeCase]`      | Value must be in `snake_case` format    |
| `[PositiveNumber]` | Value must be a positive number (≥ 0)   |
| `[MinValue(n)]`    | Minimum numeric value                   |

---

## Response Format

All responses use `ResponseHelper` from `Sindika.AspNet.RequestResponse`:

### Success Response

```csharp
ResponseHelper.Success<object>(data, "message", info)
```

Returns:

```json
{
    "success": true,
    "code": "200",
    "message": "message",
    "data": { ... },
    "info": { ... }
}
```

### Error Response

```csharp
ResponseHelper.Error<object, object>(data, "ERR-CODE", "message")
```

Returns:

```json
{
    "success": false,
    "code": "ERR-CODE",
    "message": "message",
    "data": null,
    "error": { ... }
}
```

---

## Mapster Object Mapping

The boilerplate uses **Mapster** for mapping between request models and DTOs:

```csharp
var param = request.Data.Adapt<ExampleParam>();
```

### Important Mapping Rules

1. **Property name matching** — Mapster maps properties by name. Ensure request models, DTOs, and entities use consistent property names.

2. **`CreatedBy` / `UpdatedBy` assignment** — These are set by the controller after mapping, not by the client:

```csharp
var param = request.Data.Adapt<ExampleParam>();
param.CreatedBy = Name;  // From BaseController
```

3. **Custom mapping** — When property names differ, configure in `Configuration/MapsterConfiguration.cs`.

---

## AuthController (Special Controller)

The `AuthController` does **not** extend `BaseController`. It inherits from `ControllerBase` directly because it handles authentication before a user identity exists:

```csharp
[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
```

### Endpoints

| Endpoint                                                    | Method | Auth    | Description                      |
| ----------------------------------------------------------- | ------ | ------- | -------------------------------- |
| `api/v1/auth/generate?platform={platform}`                  | GET    | Public  | Generate Keycloak login URL      |
| `api/v1/auth/token`                                         | POST   | Public  | Exchange auth code for JWT token |
| `api/v1/auth/logout?platform={platform}`                    | GET    | Public  | Generate Keycloak logout URL     |
| `api/v1/auth/userinfo`                                      | GET    | Private | Get current user info            |
| `api/v1/auth/roles`                                         | POST   | Private | Get user's roles with pagination |
| `api/v1/auth/roles/{roleId}/page/pagination`                | POST   | Private | Get role page access             |
| `api/v1/auth/roles/{roleId}/page/{pageId}/event/pagination` | POST   | Private | Get role page event access       |

---

## BaseUserTypeRoleController (Generic Controller)

A generic abstract controller for managing user type role pagination:

```csharp
[Controller]
public abstract class BaseUserTypeRoleController<TRequest, TPaginationDTO>
    : ControllerBase
    where TRequest : UserUserTypeRequest
    where TPaginationDTO : PaginationBaseItem
```

This provides:

- `POST pagination` — Get roles with pagination
- `POST {id}/pagination` — Get role-specific entities with pagination

Feature-specific controllers inherit from this to provide user type management endpoints.
