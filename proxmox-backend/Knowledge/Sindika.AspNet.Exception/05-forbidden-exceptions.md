# Forbidden Exceptions (HTTP 403)

Forbidden exceptions indicate that the server understood the request but refuses to authorize it. This is different from 401 Unauthorized - the client's identity is known, but they lack permission to access the resource.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.Forbidden;
```

---

## ForbiddenException (Base Class)

The base class for all 403 Forbidden exceptions.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.Forbidden
{
    public class ForbiddenException : BaseException
    {
        public ForbiddenException(string code, string message)
            : base(HttpStatusCode.Forbidden, code, message)
        {
        }
    }
}
```

### Usage

```csharp
// For custom forbidden scenarios
throw new ForbiddenException("ERR-FORB-CUSTOM", "Custom access denied message");
```

---

## RoleBasedAccessDeniedException

Thrown when the user's role does not permit access to a resource.

| Property        | Value                                                                                                                           |
| --------------- | ------------------------------------------------------------------------------------------------------------------------------- |
| **Error Code**  | `ERR-FORB-006`                                                                                                                  |
| **Message**     | Your current role does not permit access to this resource. Please contact your administrator to request additional permissions. |
| **HTTP Status** | 403 Forbidden                                                                                                                   |

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.Forbidden
{
    public class RoleBasedAccessDeniedException : ForbiddenException
    {
        public RoleBasedAccessDeniedException()
            : base("ERR-FORB-006",
                   "Your current role does not permit access to this resource. Please contact your administrator to request additional permissions.")
        {
        }
    }
}
```

### When to Use

```csharp
public async Task<IActionResult> AdminDashboard()
{
    var user = await GetCurrentUserAsync();

    if (!user.Roles.Contains("Admin"))
    {
        throw new RoleBasedAccessDeniedException();
    }

    return View();
}
```

### Practical Example: Authorization Service

```csharp
using Sindika.AspNet.Exceptions.Forbidden;

public class AuthorizationService
{
    public void RequireRole(ClaimsPrincipal user, params string[] requiredRoles)
    {
        var userRoles = user.FindAll(ClaimTypes.Role).Select(c => c.Value);

        if (!requiredRoles.Any(role => userRoles.Contains(role)))
        {
            throw new RoleBasedAccessDeniedException();
        }
    }

    public void RequirePermission(ClaimsPrincipal user, string permission)
    {
        var permissions = user.FindAll("Permission").Select(c => c.Value);

        if (!permissions.Contains(permission))
        {
            throw new RoleBasedAccessDeniedException();
        }
    }
}
```

---

## ApplicationAccessDeniedException

Thrown when access is denied because the resource is not associated with the user's application.

| Property        | Value                                                                                                                 |
| --------------- | --------------------------------------------------------------------------------------------------------------------- |
| **Error Code**  | `ERR-FORB-007`                                                                                                        |
| **Message**     | Access denied: You do not have permission to access this resource because it is not associated with your application. |
| **HTTP Status** | 403 Forbidden                                                                                                         |

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.Forbidden
{
    public class ApplicationAccessDeniedException : ForbiddenException
    {
        private static readonly string ErrorCode = "ERR-FORB-007";
        private static readonly string DefaultMessage =
            "Access denied: You do not have permission to access this resource because it is not associated with your application.";

        public ApplicationAccessDeniedException()
            : base(ErrorCode, DefaultMessage)
        {
        }
    }
}
```

### When to Use

This exception is particularly useful in multi-tenant applications where resources are scoped to specific applications or tenants.

```csharp
public async Task<Document> GetDocumentAsync(Guid documentId, Guid applicationId)
{
    var document = await _documentRepository.FindByIdAsync(documentId);

    if (document == null)
    {
        throw new NotFoundException($"Document {documentId} not found");
    }

    // Check if document belongs to the requesting application
    if (document.ApplicationId != applicationId)
    {
        throw new ApplicationAccessDeniedException();
    }

    return document;
}
```

### Multi-Tenant Authorization Example

```csharp
using Sindika.AspNet.Exceptions.Forbidden;

public class TenantAuthorizationService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantAuthorizationService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void ValidateResourceOwnership<T>(T resource) where T : ITenantResource
    {
        var currentTenantId = GetCurrentTenantId();

        if (resource.TenantId != currentTenantId)
        {
            throw new ApplicationAccessDeniedException();
        }
    }

    public void ValidateApplicationAccess(Guid resourceApplicationId)
    {
        var currentApplicationId = GetCurrentApplicationId();

        if (resourceApplicationId != currentApplicationId)
        {
            throw new ApplicationAccessDeniedException();
        }
    }

    private Guid GetCurrentTenantId()
    {
        var claim = _httpContextAccessor.HttpContext?.User
            .FindFirst("tenant_id")?.Value;
        return Guid.Parse(claim ?? throw new UnauthorizedException("ERR-AUTH-TENANT", "Tenant not identified"));
    }

    private Guid GetCurrentApplicationId()
    {
        var claim = _httpContextAccessor.HttpContext?.User
            .FindFirst("app_id")?.Value;
        return Guid.Parse(claim ?? throw new UnauthorizedException("ERR-AUTH-APP", "Application not identified"));
    }
}
```

---

## Error Code Summary

| Error Code     | Exception Class                    | Description                              |
| -------------- | ---------------------------------- | ---------------------------------------- |
| `ERR-FORB-006` | `RoleBasedAccessDeniedException`   | User role lacks permission               |
| `ERR-FORB-007` | `ApplicationAccessDeniedException` | Resource not in user's application scope |

---

## Difference Between 401 and 403

| Aspect             | 401 Unauthorized                    | 403 Forbidden                      |
| ------------------ | ----------------------------------- | ---------------------------------- |
| **Identity Known** | No                                  | Yes                                |
| **When to Use**    | Authentication required or failed   | Authenticated but lacks permission |
| **User Action**    | Log in or provide valid credentials | Contact admin for permissions      |
| **Example**        | No token provided, token expired    | User trying to access admin page   |

### Code Example

```csharp
public async Task<IActionResult> GetSecretReport(int reportId)
{
    var user = await GetCurrentUserAsync();

    // No user authenticated - 401
    if (user == null)
    {
        throw new TokenNotProvidedException();
    }

    // User authenticated but doesn't have permission - 403
    if (!user.HasPermission("ViewSecretReports"))
    {
        throw new RoleBasedAccessDeniedException();
    }

    return await GetReportAsync(reportId);
}
```

---

## Complete Authorization Middleware Example

```csharp
using Sindika.AspNet.Exceptions.Forbidden;
using Sindika.AspNet.Exceptions.Unauthorized;

public class AuthorizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IAuthorizationService _authService;

    public AuthorizationMiddleware(RequestDelegate next, IAuthorizationService authService)
    {
        _next = next;
        _authService = authService;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var authorizeAttribute = endpoint?.Metadata.GetMetadata<AuthorizeAttribute>();

        if (authorizeAttribute != null)
        {
            // Check if user is authenticated
            if (!context.User.Identity?.IsAuthenticated ?? true)
            {
                throw new TokenNotProvidedException();
            }

            // Check role requirements
            if (!string.IsNullOrEmpty(authorizeAttribute.Roles))
            {
                var requiredRoles = authorizeAttribute.Roles.Split(',');
                var userRoles = context.User.FindAll(ClaimTypes.Role).Select(c => c.Value);

                if (!requiredRoles.Any(role => userRoles.Contains(role.Trim())))
                {
                    throw new RoleBasedAccessDeniedException();
                }
            }

            // Check policy requirements
            if (!string.IsNullOrEmpty(authorizeAttribute.Policy))
            {
                var result = await _authService.AuthorizeAsync(
                    context.User,
                    authorizeAttribute.Policy);

                if (!result.Succeeded)
                {
                    throw new RoleBasedAccessDeniedException();
                }
            }
        }

        await _next(context);
    }
}
```

---

## Best Practices

1. **Use 403 only when the user is authenticated** - If the user's identity is unknown, use 401 instead.

2. **Provide actionable messages** - Tell users what they need to do (e.g., contact administrator).

3. **Log forbidden attempts** - This can help detect potential security issues.

```csharp
public void EnforcePermission(string permission)
{
    if (!CurrentUser.HasPermission(permission))
    {
        _logger.LogWarning(
            "Access denied for user {UserId} attempting to access {Permission}",
            CurrentUser.Id,
            permission);

        throw new RoleBasedAccessDeniedException();
    }
}
```

4. **Consider rate limiting** - Multiple 403 responses might indicate an attack.

5. **Don't reveal resource existence** - In some cases, return 404 instead of 403 to avoid revealing that a resource exists.
