# File Storage

## Introduction

The boilerplate provides a file storage abstraction via `Sindika.AspNet.Storage`, supporting multiple cloud storage providers (MinIO, DigitalOcean Spaces, Wasabi, GCP, Azure). The `FileService` and `FileController` implement upload and download operations using the `IStorageService` interface.

---

## Architecture

```
API/Controllers/FileController.cs        → HTTP endpoints
API/Models/File/UploadFileRequest.cs      → Upload request model
Application/Interfaces/Services/IFileService.cs  → Service interface
Application/Services/FileService.cs       → Service implementation
```

---

## IStorageService

The `IStorageService` interface (from `Sindika.AspNet.Storage.Interfaces`) provides:

| Method                                    | Description                  |
| ----------------------------------------- | ---------------------------- |
| `UploadFile(string path, Stream content)` | Upload a file to storage     |
| `GetFile(string path)` → `Stream`         | Download a file from storage |

---

## FileService

Implements `IFileService` by delegating to `IStorageService`:

```csharp
public class FileService : BaseAppService<FileService, Context>, IFileService
{
    private readonly IStorageService _storageService;

    public FileService(
        IConfiguration configuration,
        ILogger<FileService> logger,
        IUnitOfWork<Context> unitOfWork,
        IStorageService storageService
    ) : base(configuration, logger, unitOfWork)
    {
        _storageService = storageService;
    }

    public async Task UploadFile(string filePath, Stream content)
    {
        try
        {
            StartOperation("UPSERT");
            await _storageService.UploadFile(filePath, content);
        }
        finally
        {
            EndOperation();
        }
    }

    public async Task<Stream> GetFile(string filePath)
    {
        try
        {
            StartOperation("GET");
            var stream = await _storageService.GetFile(filePath);
            if (stream == null || stream.Length == 0)
            {
                throw new FileNotFoundException(
                    "The requested file is not found or is empty.");
            }
            return stream;
        }
        finally
        {
            EndOperation();
        }
    }
}
```

---

## FileController

```csharp
[Page("file", "File Management")]
[PrivateScope]
[ApiController]
[Route("api/v1/file")]
public class FileController : ControllerBase
{
    private readonly IFileService _fileService;
    private readonly IContentTypeProvider _contentTypeProvider;

    // Upload endpoint
    [Event("upsert")]
    [HttpPost("upload-file")]
    public async Task<IActionResult> UploadFile([FromForm] UploadFileRequest request)
    {
        using var stream = request.File.OpenReadStream();
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.File.FileName)}";
        var filePath = $"{request.Folder}/{fileName}";

        await _fileService.UploadFile(filePath, stream);
        return Ok(ResponseHelper.Success<object>(filePath, "Upload file successfully"));
    }

    // Download endpoint
    [Event("view")]
    [HttpGet("get-file/{filePath}")]
    [PublicScope]
    public async Task<IActionResult> GetFile(string filePath)
    {
        var stream = await _fileService.GetFile(filePath);
        var contentType = _contentTypeProvider.TryGetContentType(filePath, out var type)
            ? type : "application/octet-stream";
        return File(stream, contentType, Path.GetFileName(filePath));
    }
}
```

### Key Points

- **Upload** uses `[FromForm]` for multipart form data
- **File naming** generates a unique GUID filename to prevent collisions
- **Download** uses `[PublicScope]` for public access (no auth required)
- **Content type detection** uses `IContentTypeProvider` (registered as singleton)

---

## Upload Request Model

```csharp
public class UploadFileRequest
{
    public IFormFile File { get; set; }
    public string Folder { get; set; } = string.Empty;
}
```

---

## Storage Configuration

### MinIO (Default)

```json
{
  "StorageSettings": {
    "ActiveProvider": "MinIO",
    "MinIO": {
      "Endpoint": "localhost",
      "Port": "9000",
      "AccessKey": "minioadmin",
      "SecretKey": "minioadmin",
      "BucketName": "my-bucket",
      "UseSSL": false
    }
  }
}
```

### Registration

```csharp
builder.Services.AddStorageService(builder.Configuration);
builder.Services.AddSingleton<IContentTypeProvider, FileExtensionContentTypeProvider>();
```

---

## Adding Custom Storage Logic

To extend the file service with custom behavior:

```csharp
public interface IFileService : IBaseService
{
    Task UploadFile(string filePath, Stream content);
    Task<Stream> GetFile(string filePath);
    Task DeleteFile(string filePath);  // Custom addition
}
```
