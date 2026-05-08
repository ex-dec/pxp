# Utility Functions

Documentation for utility functions exported from the library.

## Pagination Utilities

Utilities for converting between TanStack Table sort format and API sort format.

### toSortOption

Converts TanStack Table `ColumnSort[]` to API `SortOption[]`.

```typescript
import { toSortOption } from "@sindika/query-toolkit";

// TanStack Table format
const columnSorts: ColumnSort[] = [
  { id: "name", desc: false },
  { id: "createdAt", desc: true }
];

// Convert to API format
const sortOptions: SortOption[] = toSortOption(columnSorts);
// Result:
// [
//   { field: "name", direction: "asc" },
//   { field: "createdAt", direction: "desc" },
// ]
```

**Type Signature:**

```typescript
function toSortOption(input: ColumnSort[]): SortOption[];
```

---

### toColumnSort

Converts API `SortOption[]` to TanStack Table `ColumnSort[]`.

```typescript
import { toColumnSort } from "@sindika/query-toolkit";

// API format
const sortOptions: SortOption[] = [
  { field: "name", direction: "asc" },
  { field: "createdAt", direction: "desc" }
];

// Convert to TanStack Table format
const columnSorts: ColumnSort[] = toColumnSort(sortOptions);
// Result:
// [
//   { id: "name", desc: false },
//   { id: "createdAt", desc: true },
// ]
```

**Type Signature:**

```typescript
function toColumnSort(input: SortOption[]): ColumnSort[];
```

---

## Response Transformers

Utilities for transforming responses, primarily for file downloads.

### transformBlob

Transforms an AxiosResponse into a Blob.

```typescript
import { transformBlob } from "@sindika/query-toolkit";

const response = await axios.get("/api/files/download/123", {
  responseType: "blob"
});

const blob = transformBlob(response);
// Use for download or display
```

**Type Signature:**

```typescript
function transformBlob(response: AxiosResponse): Blob;
```

**Example usage for download:**

```typescript
async function downloadFile(fileId: string) {
  const response = await axios.get(`/files/download/${fileId}`, {
    responseType: "blob"
  });

  const blob = transformBlob(response);

  // Create download link
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = "filename.pdf";
  link.click();
  URL.revokeObjectURL(url);
}
```

---

### transformBase64

Transforms an AxiosResponse (binary) to a Base64 string with data URL format.

```typescript
import { transformBase64 } from "@sindika/query-toolkit";

const response = await axios.get("/api/images/123", {
  responseType: "arraybuffer"
});

const result = transformBase64(response);
// result.data = "data:image/png;base64,iVBORw0KGgo..."
```

**Type Signature:**

```typescript
function transformBase64(response: AxiosResponse): BaseResponse<string>;
```

**Example usage for displaying images:**

```tsx
function UserAvatar({ userId }: { userId: string }) {
  const [imageSrc, setImageSrc] = useState<string>();

  useEffect(() => {
    async function loadImage() {
      const response = await axios.get(`/users/${userId}/avatar`, {
        responseType: "arraybuffer"
      });
      const result = transformBase64(response);
      if (result.data) {
        setImageSrc(result.data);
      }
    }
    loadImage();
  }, [userId]);

  return <img src={imageSrc} alt="Avatar" />;
}
```

---

### transformBlob2

Transforms an AxiosResponse to a Blob with error handling. If the response is a JSON error, rejects with an error message.

```typescript
import { transformBlob2 } from "@sindika/query-toolkit";

try {
  const response = await axios.get("/api/files/download/123", {
    responseType: "blob"
  });

  const blob = await transformBlob2(response);
  // Success: blob is Blob
  downloadBlob(blob);
} catch (error) {
  // Error: error is BaseResponse<null>
  toast.error(error.message);
}
```

**Type Signature:**

```typescript
async function transformBlob2(response: AxiosResponse): Promise<BaseResponse<null> | Blob>;
```

**Complete usage example:**

```typescript
async function downloadReport(reportId: string) {
  try {
    const response = await axios.get(`/reports/download/${reportId}`, {
      responseType: "blob"
    });

    const result = await transformBlob2(response);

    if (result instanceof Blob) {
      // Success - download file
      const url = URL.createObjectURL(result);
      const link = document.createElement("a");
      link.href = url;
      link.download = `report-${reportId}.pdf`;
      link.click();
      URL.revokeObjectURL(url);
    }
  } catch (error) {
    // Error from API (e.g., report not found)
    const apiError = error as BaseResponse<null>;
    toast.error(apiError.message || "Download failed");
  }
}
```

---

## Usage with Repository

These utilities are rarely used directly. They are typically used in custom repository methods:

```typescript
const fileRepository = createRepository()({
  only: [],
  collection: "file",
  http: axios,
  extraMethods: ({ http, collection }) => ({
    // Download file as blob
    download: async (
      { pathParam }: RequestParam<undefined, { id: string }>,
      option?: AxiosRequestConfig
    ) => {
      const response = await http.get(`${collection}/download/${pathParam.id}`, {
        responseType: "blob",
        signal: option?.signal
      });
      return transformBlob2(response);
    },

    // Get image as base64
    getImage: async (
      { pathParam }: RequestParam<undefined, { id: string }>,
      option?: AxiosRequestConfig
    ) => {
      const response = await http.get(`${collection}/image/${pathParam.id}`, {
        responseType: "arraybuffer",
        signal: option?.signal
      });
      return transformBase64(response);
    }
  })
});
```
