# Password Hashers

The library provides multiple password hashing implementations with a common interface for secure password storage.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Interfaces;
using Sindika.AspNet.Authentication.Services;
using sindika.aspnet.authentication.DTOs;
```

## Interface

```csharp
public interface IPasswordHasher
{
    /// <summary>
    /// Provider name identifier
    /// </summary>
    string Provider { get; }

    /// <summary>
    /// Hash a plaintext password
    /// </summary>
    string Hash(string password);

    /// <summary>
    /// Check if this hasher can handle the given hash format
    /// </summary>
    bool CanHandle(string hash);

    /// <summary>
    /// Verify a password against a hash
    /// </summary>
    bool Verify(string password, string hash);

    /// <summary>
    /// Check if hash needs to be re-hashed with current settings
    /// </summary>
    bool NeedsRehash(string hash);
}
```

## Available Implementations

| Provider | Class                          | Hash Prefix  | Security Level |
| -------- | ------------------------------ | ------------ | -------------- |
| BCrypt   | `BCryptPasswordHasher`         | `$2`         | High           |
| Argon2id | `Argon2IdPasswordHasher`       | `$argon2id$` | Very High      |
| PBKDF2   | `Pbkdf2PasswordPasswordHasher` | `$pbkdf2$`   | High           |

---

## BCrypt Password Hasher

Industry-standard password hashing using the BCrypt algorithm.

### Configuration

```json
{
  "Security": {
    "Provider": "BCrypt",
    "BCrypt": {
      "WorkFactor": 12
    }
  }
}
```

| Setting      | Type  | Default | Description                     |
| ------------ | ----- | ------- | ------------------------------- |
| `WorkFactor` | `int` | -       | Cost factor (10-14 recommended) |

### Hash Format

```
$2a$12$abcdefghijklmnopqrstuvwxyz012345678901234567890
│  │  └── Salt + Hash (22 + 31 chars)
│  └── Cost Factor
└── BCrypt Identifier
```

### Usage

```csharp
// Registration
builder.Services.AddPasswordSecurity(builder.Configuration);

// Injection
private readonly IPasswordHasher _passwordHasher;

// Hash a password
string hash = _passwordHasher.Hash("user_password");
// Result: $2a$12$...

// Verify a password
bool isValid = _passwordHasher.Verify("user_password", hash);

// Check if rehash needed (e.g., work factor changed)
if (_passwordHasher.NeedsRehash(hash))
{
    string newHash = _passwordHasher.Hash("user_password");
    // Update stored hash
}
```

---

## Argon2id Password Hasher

Memory-hard password hashing using Argon2id, winner of the Password Hashing Competition.

### Configuration

```json
{
  "Security": {
    "Provider": "Argon2id",
    "Argon2id": {
      "PasswordHash": {
        "MemorySizeKb": 131072,
        "Iterations": 3,
        "Parallelism": 4,
        "SaltSize": 16,
        "HashSize": 32
      }
    }
  }
}
```

### Options Class

```csharp
public class Argon2HashOptions
{
    public int MemorySizeKb { get; set; } = 131072; // 128 MB
    public int Iterations { get; set; } = 3;
    public int Parallelism { get; set; } = Environment.ProcessorCount;
    public int SaltSize { get; set; } = 16;
    public int HashSize { get; set; } = 32;
}
```

| Setting        | Type  | Default   | Description                         |
| -------------- | ----- | --------- | ----------------------------------- |
| `MemorySizeKb` | `int` | 131072    | Memory usage in KB (128 MB default) |
| `Iterations`   | `int` | 3         | Time cost (iterations)              |
| `Parallelism`  | `int` | CPU count | Degree of parallelism               |
| `SaltSize`     | `int` | 16        | Salt size in bytes                  |
| `HashSize`     | `int` | 32        | Output hash size in bytes           |

### Hash Format

```
$argon2id$v=19$m=131072,t=3,p=4$BASE64_SALT$BASE64_HASH
│        │   │        │   │   │            └── Hash (Base64)
│        │   │        │   │   └── Salt (Base64)
│        │   │        │   └── Parallelism
│        │   │        └── Iterations (time cost)
│        │   └── Memory in KB
│        └── Version
└── Algorithm Identifier
```

### Usage

```csharp
// Hash a password
string hash = _passwordHasher.Hash("secure_password");
// Result: $argon2id$v=19$m=131072,t=3,p=4$...

// Verify
bool isValid = _passwordHasher.Verify("secure_password", hash);

// Check if parameters changed
if (_passwordHasher.NeedsRehash(hash))
{
    // Memory size, iterations, or parallelism changed
    string newHash = _passwordHasher.Hash("secure_password");
}
```

---

## PBKDF2 Password Hasher

Password-Based Key Derivation Function 2, a widely-supported standard.

### Configuration

```json
{
  "Security": {
    "Provider": "PBKDF2",
    "PBKDF2": {
      "PasswordHash": {
        "Iterations": 310000,
        "SaltSize": 16,
        "HashSize": 32,
        "Algorithm": "SHA256"
      }
    }
  }
}
```

### Options Class

```csharp
public class Pbkdf2Options
{
    public int Iterations { get; set; }
    public int SaltSize { get; set; }
    public int HashSize { get; set; }
    public string Algorithm { get; set; } = "SHA256";
}
```

| Setting      | Type     | Default  | Description                             |
| ------------ | -------- | -------- | --------------------------------------- |
| `Iterations` | `int`    | -        | Number of iterations                    |
| `SaltSize`   | `int`    | -        | Salt size in bytes                      |
| `HashSize`   | `int`    | -        | Output hash size in bytes               |
| `Algorithm`  | `string` | "SHA256" | Hash algorithm (SHA256, SHA384, SHA512) |

### Hash Format

```
$pbkdf2$SHA256$310000$BASE64_SALT$BASE64_HASH
│       │      │      │           └── Hash (Base64)
│       │      │      └── Salt (Base64)
│       │      └── Iterations
│       └── Algorithm
└── Identifier
```

### Usage

```csharp
// Hash
string hash = _passwordHasher.Hash("password123");
// Result: $pbkdf2$SHA256$310000$...

// Verify
bool isValid = _passwordHasher.Verify("password123", hash);

// Check for rehash (iterations or algorithm changed)
if (_passwordHasher.NeedsRehash(hash))
{
    string newHash = _passwordHasher.Hash("password123");
}
```

---

## Service Registration

The `AddPasswordSecurity` extension method registers the appropriate hasher based on configuration:

```csharp
// In Program.cs
builder.Services.AddPasswordSecurity(builder.Configuration);
```

### Extension Method Implementation

```csharp
public static IServiceCollection AddPasswordSecurity(
    this IServiceCollection services,
    IConfiguration configuration)
{
    var provider = configuration.GetValue<string>("Security:Provider")
        ?? throw new InvalidOperationException("Security provider not configured");

    switch (provider)
    {
        case "Argon2id":
            services.Configure<Argon2HashOptions>(
                configuration.GetSection("Security:Argon2id:PasswordHash"));
            services.AddSingleton<IPasswordHasher, Argon2IdPasswordHasher>();
            break;

        case "PBKDF2":
            services.Configure<Pbkdf2Options>(
                configuration.GetSection("Security:PBKDF2:PasswordHash"));
            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordPasswordHasher>();
            break;

        case "BCrypt":
            services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
            break;

        default:
            throw new InvalidOperationException($"Invalid password security provider: {provider}");
    }

    return services;
}
```

## Multi-Algorithm Support

When migrating from one algorithm to another, use `CanHandle` to determine the right verifier:

```csharp
public class MigrationPasswordService
{
    private readonly IPasswordHasher _primaryHasher;
    private readonly BCryptPasswordHasher _bcryptHasher;
    private readonly Argon2IdPasswordHasher _argon2Hasher;

    public bool VerifyAndMigrate(string password, ref string hash)
    {
        // Determine which hasher can handle this hash
        IPasswordHasher? hasher = null;

        if (_argon2Hasher.CanHandle(hash))
            hasher = _argon2Hasher;
        else if (_bcryptHasher.CanHandle(hash))
            hasher = _bcryptHasher;

        if (hasher == null)
            return false;

        // Verify password
        if (!hasher.Verify(password, hash))
            return false;

        // Migrate to primary hasher if different or needs rehash
        if (hasher.Provider != _primaryHasher.Provider ||
            _primaryHasher.NeedsRehash(hash))
        {
            hash = _primaryHasher.Hash(password);
            // Save new hash to database
        }

        return true;
    }
}
```

## Security Recommendations

> [!IMPORTANT]
> **Recommended Settings for Production:**

### Argon2id (Recommended)

```json
{
  "MemorySizeKb": 65536, // 64 MB minimum
  "Iterations": 3, // 3+ iterations
  "Parallelism": 4, // 4 threads
  "SaltSize": 16, // 16 bytes
  "HashSize": 32 // 32 bytes
}
```

### BCrypt

```json
{
  "WorkFactor": 12 // 12 for interactive, 14+ for non-interactive
}
```

### PBKDF2

```json
{
  "Iterations": 310000, // OWASP recommendation for SHA256
  "SaltSize": 16,
  "HashSize": 32,
  "Algorithm": "SHA256"
}
```

## Complete Usage Example

```csharp
using Sindika.AspNet.Authentication.Interfaces;

[ApiController]
[Route("api/users")]
public class UserController : ControllerBase
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly MyDbContext _context;

    public UserController(IPasswordHasher passwordHasher, MyDbContext context)
    {
        _passwordHasher = passwordHasher;
        _context = context;
    }

    [HttpPost("register")]
    [PublicScope]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        // Hash the password before storing
        var user = new User
        {
            Email = dto.Email,
            PasswordHash = _passwordHasher.Hash(dto.Password),
            PasswordProvider = _passwordHasher.Provider
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Created($"/api/users/{user.Id}", new { user.Id });
    }

    [HttpPost("change-password")]
    [ProtectedScope]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userId = User.FindFirst("sub")?.Value;
        var user = await _context.Users.FindAsync(Guid.Parse(userId!));

        if (user == null)
            return NotFound();

        // Verify current password
        if (!_passwordHasher.Verify(dto.CurrentPassword, user.PasswordHash))
            return BadRequest("Current password is incorrect");

        // Hash and save new password
        user.PasswordHash = _passwordHasher.Hash(dto.NewPassword);
        user.PasswordProvider = _passwordHasher.Provider;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Password changed successfully" });
    }
}
```

## Related Documentation

- [Configuration Reference](14-configuration.md) - Complete security configuration
- [Extensions](10-extensions.md) - AddPasswordSecurity extension
