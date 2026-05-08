# JWT Service

The `JwtService` provides JWT token generation, validation, and user information extraction.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Interfaces;
using Sindika.AspNet.Authentication.Services;
```

## Interface

```csharp
public interface IJwtService
{
    /// <summary>
    /// Health check for the JWT service
    /// </summary>
    Task CheckHealthAsync();

    /// <summary>
    /// Generate a JWT token with the specified claims
    /// </summary>
    /// <param name="claims">Claims to include in the token</param>
    /// <param name="expires">Optional expiration time (default: 1 hour)</param>
    /// <returns>JWT token string</returns>
    string GenerateToken(IEnumerable<Claim> claims, DateTime? expires = null);

    /// <summary>
    /// Extract user information from an access token
    /// </summary>
    /// <typeparam name="TUserDTO">Type to deserialize user info into</typeparam>
    /// <param name="accessToken">JWT access token</param>
    /// <returns>Deserialized user information</returns>
    TUserDTO GetUserInfoAsync<TUserDTO>(string accessToken);

    /// <summary>
    /// Validate token and return ClaimsPrincipal
    /// </summary>
    /// <param name="accessToken">JWT access token</param>
    /// <returns>ClaimsPrincipal if valid, throws exception otherwise</returns>
    Task<ClaimsPrincipal?> GetPrincipalFromTokenAsync(string accessToken);
}
```

## Configuration

Add the following to your `appsettings.json`:

```json
{
  "Jwt": {
    "SecretKey": "your-secret-key-minimum-32-characters-long-for-hs256",
    "Issuer": "https://your-application.com",
    "Audience": "https://your-application.com"
  }
}
```

| Setting         | Required | Description                                     |
| --------------- | -------- | ----------------------------------------------- |
| `Jwt:SecretKey` | Yes      | Secret key for signing (min 32 chars for HS256) |
| `Jwt:Issuer`    | Yes      | Token issuer identifier                         |
| `Jwt:Audience`  | Yes      | Token audience identifier                       |

> [!CAUTION]
> Never commit your secret key to source control. Use environment variables or a secret manager in production.

## Service Registration

The `JwtService` is typically registered as a scoped service:

```csharp
builder.Services.AddScoped<IJwtService, JwtService>();
```

## Token Generation

### Basic Token Generation

```csharp
public class AuthController : ControllerBase
{
    private readonly IJwtService _jwtService;

    public AuthController(IJwtService jwtService)
    {
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    [PublicScope]
    public IActionResult Login([FromBody] LoginDto dto)
    {
        // Validate credentials...

        var claims = new List<Claim>
        {
            new Claim("sub", user.Id.ToString()),
            new Claim("name", user.Username),
            new Claim("email", user.Email),
            new Claim(ClaimTypes.Role, "ADMIN"),
            new Claim(ClaimTypes.Role, "USER"),
            new Claim("is_super", "False")
        };

        var token = _jwtService.GenerateToken(claims);

        return Ok(new { access_token = token });
    }
}
```

### Token with Custom Expiration

```csharp
// Token expires in 24 hours
var token = _jwtService.GenerateToken(claims, DateTime.UtcNow.AddHours(24));

// Token expires in 7 days
var token = _jwtService.GenerateToken(claims, DateTime.UtcNow.AddDays(7));
```

### Default Claims

If not provided, the service automatically adds:

- `is_super`: "False" (if not present in claims)

### Generated Token Structure

The generated JWT contains:

- **Header**: Algorithm (HS256) and token type
- **Payload**: All provided claims plus `iss`, `aud`, `exp`
- **Signature**: HMAC-SHA256 signature

## Token Validation

### Getting ClaimsPrincipal

```csharp
public async Task<IActionResult> ValidateToken(string token)
{
    try
    {
        var principal = await _jwtService.GetPrincipalFromTokenAsync(token);

        if (principal == null)
        {
            return Unauthorized("Invalid token");
        }

        var userId = principal.FindFirst("sub")?.Value;
        var userName = principal.FindFirst("name")?.Value;
        var roles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value);

        return Ok(new { userId, userName, roles });
    }
    catch (AccessTokenExpiredException)
    {
        return Unauthorized("Token has expired");
    }
}
```

### Validation Parameters

The service validates tokens with these parameters:

| Parameter                  | Value           | Description                       |
| -------------------------- | --------------- | --------------------------------- |
| `ValidateIssuer`           | `true`          | Issuer must match configuration   |
| `ValidateAudience`         | `true`          | Audience must match configuration |
| `ValidateLifetime`         | `true`          | Token must not be expired         |
| `ValidateIssuerSigningKey` | `true`          | Signature must be valid           |
| `ClockSkew`                | `TimeSpan.Zero` | No clock skew tolerance           |

## Extracting User Information

### Generic User DTO

```csharp
public class UserInfoDto
{
    [JsonPropertyName("sub")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}

// Usage
var userInfo = _jwtService.GetUserInfoAsync<UserInfoDto>(accessToken);
Console.WriteLine($"User: {userInfo.Name} ({userInfo.Email})");
```

### Full Payload Access

```csharp
public class TokenPayloadDto
{
    [JsonPropertyName("sub")]
    public string Subject { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("iss")]
    public string Issuer { get; set; } = string.Empty;

    [JsonPropertyName("aud")]
    public string Audience { get; set; } = string.Empty;

    [JsonPropertyName("exp")]
    public long Expiration { get; set; }

    [JsonPropertyName("is_super")]
    public string IsSuper { get; set; } = "False";
}
```

## Exception Handling

The service throws specific exceptions for different validation failures:

| Exception                              | Cause                          | HTTP Status |
| -------------------------------------- | ------------------------------ | ----------- |
| `NotFoundException`                    | Access token not provided      | 404         |
| `AccessTokenExpiredException`          | Token has expired              | 401         |
| `AccessTokenInvalidAudienceException`  | Audience claim mismatch        | 401         |
| `AccessTokenInvalidIssuerException`    | Issuer claim mismatch          | 401         |
| `AccessTokenNotYetValidException`      | Token `nbf` claim is in future | 401         |
| `AccessTokenReplayDetectedException`   | Token replay detected          | 401         |
| `AccessTokenDecryptionFailedException` | General validation failure     | 401         |

### Exception Handling Example

```csharp
[HttpGet("validate")]
public async Task<IActionResult> ValidateToken([FromHeader] string authorization)
{
    try
    {
        var token = authorization?.Replace("Bearer ", "");
        if (string.IsNullOrEmpty(token))
            return BadRequest("Token required");

        var principal = await _jwtService.GetPrincipalFromTokenAsync(token);
        return Ok(new { valid = true, user = principal?.Identity?.Name });
    }
    catch (AccessTokenExpiredException)
    {
        return Unauthorized(new { error = "token_expired", message = "Token has expired" });
    }
    catch (AccessTokenInvalidAudienceException)
    {
        return Unauthorized(new { error = "invalid_audience", message = "Invalid token audience" });
    }
    catch (AccessTokenInvalidIssuerException)
    {
        return Unauthorized(new { error = "invalid_issuer", message = "Invalid token issuer" });
    }
    catch (Exception)
    {
        return Unauthorized(new { error = "invalid_token", message = "Token validation failed" });
    }
}
```

## Health Check

```csharp
public class HealthController : ControllerBase
{
    private readonly IJwtService _jwtService;

    [HttpGet("jwt")]
    public async Task<IActionResult> CheckJwtHealth()
    {
        try
        {
            await _jwtService.CheckHealthAsync();
            return Ok(new { status = "healthy" });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { status = "unhealthy", error = ex.Message });
        }
    }
}
```

## Complete Usage Example

```csharp
using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.Authentication.Attributes;
using Sindika.AspNet.Authentication.Interfaces;
using System.Security.Claims;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IJwtService _jwtService;
    private readonly IPasswordHasher _passwordHasher;

    public AuthController(IJwtService jwtService, IPasswordHasher passwordHasher)
    {
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
    }

    [HttpPost("login")]
    [PublicScope]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // 1. Validate user credentials (pseudo-code)
        var user = await GetUserByEmail(request.Email);
        if (user == null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { error = "Invalid credentials" });
        }

        // 2. Build claims
        var claims = new List<Claim>
        {
            new Claim("sub", user.Id.ToString()),
            new Claim("name", user.Username),
            new Claim("email", user.Email),
            new Claim("is_super", user.IsSuper.ToString())
        };

        // Add all user roles
        foreach (var role in user.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role.Code));
        }

        // 3. Generate token (expires in 8 hours)
        var accessToken = _jwtService.GenerateToken(claims, DateTime.UtcNow.AddHours(8));

        // 4. Return token
        return Ok(new
        {
            access_token = accessToken,
            token_type = "Bearer",
            expires_in = 28800, // 8 hours in seconds
            roles = user.Roles.Select(r => r.Code)
        });
    }

    [HttpGet("me")]
    [ProtectedScope]
    public IActionResult GetCurrentUser()
    {
        return Ok(new
        {
            id = User.FindFirst("sub")?.Value,
            name = User.FindFirst("name")?.Value,
            email = User.FindFirst("email")?.Value,
            roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value),
            isSuper = User.FindFirst("is_super")?.Value == "True"
        });
    }

    [HttpPost("refresh")]
    [ProtectedScope]
    public IActionResult RefreshToken()
    {
        // Clone existing claims and generate new token
        var claims = User.Claims.ToList();
        var newToken = _jwtService.GenerateToken(claims, DateTime.UtcNow.AddHours(8));

        return Ok(new { access_token = newToken });
    }
}
```

## Related Documentation

- [Middlewares](04-middlewares.md) - Token validation in request pipeline
- [Configuration Reference](14-configuration.md) - JWT configuration options
