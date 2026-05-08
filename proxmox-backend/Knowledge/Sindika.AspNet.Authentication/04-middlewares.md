# Middlewares

The library provides two middleware components for handling authentication and authorization in the ASP.NET Core request pipeline.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Middleware;
```

## Middleware Order

> [!IMPORTANT]
> The order of middleware registration is critical. `AuthenticationMiddleware` must be registered before `AuthorizationMiddleware`.

```csharp
var app = builder.Build();

// Authentication first
app.UseMiddleware<AuthenticationMiddleware>();

// Then authorization
app.UseMiddleware<AuthorizationMiddleware>();

app.MapControllers();
```

---

## AuthenticationMiddleware

Validates JWT tokens and populates `HttpContext.User` with the authenticated principal.

### Class Definition

```csharp
public class AuthenticationMiddleware
{
    public AuthenticationMiddleware(RequestDelegate next, ILogger<AuthenticationMiddleware> logger)

    public async Task InvokeAsync(
        HttpContext context,
        IAuthenticationService authService,
        IJwtService jwtService)
}
```

### Request Flow

```
┌─────────────────────────────────────────────────────────────┐
│                    Incoming Request                          │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
              ┌───────────────────────────────┐
              │   Has Endpoint Metadata?       │
              └───────────────────────────────┘
                     │               │
                    No              Yes
                     │               │
                     ▼               ▼
              ┌──────────┐   ┌───────────────────────────┐
              │ Pass on  │   │ Is OPTIONS Request?       │
              └──────────┘   └───────────────────────────┘
                                    │               │
                                   Yes              No
                                    │               │
                                    ▼               ▼
                             ┌──────────┐   ┌───────────────────────┐
                             │ Skip     │   │ Has PublicScope?      │
                             └──────────┘   └───────────────────────┘
                                                   │              │
                                                  Yes             No
                                                   │              │
                                                   ▼              ▼
                                            ┌──────────┐   ┌─────────────────┐
                                            │ Pass on  │   │ Extract Token   │
                                            └──────────┘   └─────────────────┘
                                                                   │
                                                                   ▼
                                                      ┌────────────────────────┐
                                                      │ Validate and Set User  │
                                                      └────────────────────────┘
                                                                   │
                                                                   ▼
                                                      ┌────────────────────────┐
                                                      │ Continue Pipeline      │
                                                      └────────────────────────┘
```

### Behavior

1. **Skip if no endpoint**: Passes request to next middleware if no endpoint is matched
2. **Skip OPTIONS**: Skips authentication for CORS preflight requests
3. **Skip PublicScope**: Passes through without token validation
4. **Token Extraction**: Extracts JWT from `Authorization: Bearer {token}` header
5. **Token Validation**: Uses `IJwtService.GetPrincipalFromTokenAsync()` to validate
6. **Additional Validation**: Calls `IAuthenticationService.ValidateTokenAsync()` for custom validation
7. **Set User**: Populates `HttpContext.User` with validated `ClaimsPrincipal`

### Exceptions Thrown

| Exception                              | Condition                                 |
| -------------------------------------- | ----------------------------------------- |
| `TokenNotProvidedException`            | No Authorization header or token is empty |
| `AccessTokenInvalidException`          | Token validation fails                    |
| `AccessTokenExpiredException`          | Token has expired                         |
| `AccessTokenInvalidAudienceException`  | Token audience doesn't match              |
| `AccessTokenInvalidIssuerException`    | Token issuer doesn't match                |
| `AccessTokenNotYetValidException`      | Token is not yet valid                    |
| `AccessTokenReplayDetectedException`   | Token replay detected                     |
| `AccessTokenDecryptionFailedException` | General token decryption failure          |

### Logging

The middleware logs:

- "No endpoint found for the request: {Path}" - Debug
- "Skipping Authentication check for HTTP OPTIONS request" - Info
- "Authenticated User Claims: {Claims}" - Info

---

## AuthorizationMiddleware

Verifies that the authenticated user has permission to access the requested resource.

### Class Definition

```csharp
public class AuthorizationMiddleware
{
    public AuthorizationMiddleware(RequestDelegate next, ILogger<AuthorizationMiddleware> logger)

    public async Task InvokeAsync(HttpContext context, IAuthorizationService authService)
}
```

### Request Flow

```
┌─────────────────────────────────────────────────────────────┐
│           Request (User already authenticated)               │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
                   ┌───────────────────┐
                   │  Get Scope Type   │
                   └───────────────────┘
                              │
          ┌───────────────────┼───────────────────┐
          │                   │                   │
          ▼                   ▼                   ▼
    ┌───────────┐      ┌────────────┐      ┌────────────┐
    │ PublicScope│      │ProtectedScope   │ PrivateScope│
    └───────────┘      └────────────┘      └────────────┘
          │                   │                   │
          ▼                   ▼                   ▼
    ┌───────────┐      ┌────────────┐      ┌────────────────────┐
    │ Pass on   │      │ Check User │      │ Check User Exists  │
    └───────────┘      │ Exists     │      │                    │
                       └────────────┘      └────────────────────┘
                              │                   │
                              ▼                   ▼
                       ┌────────────┐      ┌────────────────────┐
                       │ Pass on   │      │ Check X-Role-Active │
                       └────────────┘      └────────────────────┘
                                                  │
                                                  ▼
                                          ┌─────────────────┐
                                          │ Is Super User?  │
                                          └─────────────────┘
                                                  │
                                    Yes ──────────┴────────── No
                                     │                        │
                                     ▼                        ▼
                              ┌───────────┐      ┌──────────────────────┐
                              │ Pass on   │      │ Check Role Access    │
                              └───────────┘      │ via Redis Cache      │
                                                 └──────────────────────┘
                                                          │
                                            Has Access ───┴─── No Access
                                                 │              │
                                                 ▼              ▼
                                          ┌───────────┐  ┌─────────────────┐
                                          │ Pass on   │  │ Throw Exception │
                                          └───────────┘  └─────────────────┘
```

### Required Claims

For authorization checking, the following claims are extracted:

| Claim Type        | Description                   | Example                |
| ----------------- | ----------------------------- | ---------------------- |
| `name`            | User identifier               | "john.doe@example.com" |
| `is_super`        | Super user flag               | "True" or "False"      |
| `ClaimTypes.Role` | User roles (multiple allowed) | "ADMIN", "MANAGER"     |

### Required Headers (for PrivateScope)

| Header          | Required | Description                             |
| --------------- | -------- | --------------------------------------- |
| `X-Role-Active` | Yes      | The role to use for permission checking |

### Scope Processing

#### PublicScope

- Logs access and passes through immediately
- No user validation required

#### ProtectedScope (Default)

- Verifies user identity exists (`name` claim)
- Throws `UnauthorizedAccessAttemptException` if no user

#### PrivateScope

- Verifies user identity exists
- Requires `X-Role-Active` header
- For non-super users: checks permission via `IAuthorizationService.HasRoleAccessAsync()`
- Permission key: `{PAGE_CODE}:{EVENT_CODE}`

### Page and Event Resolution

The middleware extracts page and event information from endpoint metadata:

```csharp
var pageAttribute = endpoint.Metadata.GetMetadata<PageAttribute>();
var eventAttribute = endpoint.Metadata.GetMetadata<EventAttribute>();

string pageName = pageAttribute?.Name ?? "";
string eventCode = eventAttribute?.Code ?? "";

// Normalize: remove special characters [-_:;]
pageName = Regex.Replace(pageName, "[-_:;]", "");
eventCode = Regex.Replace(eventCode, "[-_:;]", "");
```

### Exceptions Thrown

| Exception                            | Condition                                   |
| ------------------------------------ | ------------------------------------------- |
| `UnauthorizedAccessAttemptException` | User not identified (no `name` claim)       |
| `UnauthorizedAccessAttemptException` | No `X-Role-Active` header for PrivateScope  |
| `RoleBasedAccessDeniedException`     | Role doesn't have permission for page+event |

### Logging Examples

```
// Public scope access
"Accessing a public scope endpoint: /api/health"

// Private scope access
"Accessing a private scope endpoint: /api/products"
"User: john.doe@example.com attempting to access private scope"

// Protected scope access
"Accessing a protected scope endpoint: /api/profile, User: john.doe@example.com"
```

---

## Complete Registration Example

```csharp
using Sindika.AspNet.Authentication.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ... service registration ...

var app = builder.Build();

// Global exception handler (recommended)
app.UseExceptionHandler("/error");

// CORS (if needed)
app.UseCors("AllowAll");

// Authentication middleware - validates tokens
app.UseMiddleware<AuthenticationMiddleware>();

// Authorization middleware - checks permissions
app.UseMiddleware<AuthorizationMiddleware>();

// Routing and endpoints
app.MapControllers();

app.Run();
```

## Custom Exception Handling

Handle authentication/authorization exceptions globally:

```csharp
app.UseExceptionHandler(appBuilder =>
{
    appBuilder.Run(async context =>
    {
        var exceptionHandler = context.Features.Get<IExceptionHandlerFeature>();
        var exception = exceptionHandler?.Error;

        context.Response.ContentType = "application/json";

        var (statusCode, message) = exception switch
        {
            TokenNotProvidedException => (401, "Authentication token required"),
            AccessTokenInvalidException => (401, "Invalid authentication token"),
            AccessTokenExpiredException => (401, "Authentication token expired"),
            UnauthorizedAccessAttemptException => (401, "Unauthorized access attempt"),
            RoleBasedAccessDeniedException => (403, "Insufficient permissions"),
            _ => (500, "Internal server error")
        };

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { error = message });
    });
});
```

## Related Documentation

- [Attributes](03-attributes.md) - Scope and metadata attributes
- [JWT Service](05-jwt-service.md) - Token validation details
- [Authorization Service](08-authorization-service.md) - Permission checking
