# Types Reference

Complete documentation for all types exported from the `@sindika/query-toolkit` library.

> **Note:** This document includes the complete source code for all types. When this library is installed via npm, AI agents may not have access to the source files directly. The full type definitions below ensure complete reference availability.

---

## Complete Source Code

### ApiError.ts

```typescript
export interface ErrorDetails {
  formErrors: FormError[];
  fieldErrors: Record<string, FieldError[]>;
}

export interface ApiError<T> {
  data: T;
  errorDetails: ErrorDetails;
}

export interface FieldError {
  code: string;
  message: string;
}

export interface FormError {
  code: string;
  message: string;
}
```

---

### BaseRequest.ts

```typescript
export interface BaseRequest<T> {
  data: T;
}
```

---

### BaseListRequest.ts

```typescript
export interface BaseListRequest {
  search?: string;
  sort?: SortOption[];
  pagination: Pagination;
  filter?: FilterOption[];
}

export interface FilterOption {
  field: string;
  value: string;
  operator: string;
}

export interface SortOption {
  field: string;
  direction: string;
}

export interface Pagination {
  page: number;
  pageSize: number;
}
```

---

### BaseResponse.ts

```typescript
import type { ApiError } from "./ApiError";

export interface BaseResponse<T = unknown> {
  data?: T;
  code: string;
  message: string;
  success: boolean;
  error: ApiError<T>[];
}
```

---

### PaginatedResponse.ts

```typescript
export interface PaginatedResponse<T> {
  items: T[];
  pagination: {
    page: number;
    pageSize: number;
    totalItems: number;
    totalPages: number;
  };
}
```

---

### TypeUtils.ts

```typescript
import type {
  UseQueryOptions,
  UseInfiniteQueryOptions,
  UndefinedInitialDataOptions,
  QueryKey
} from "@tanstack/react-query";

import type { RequestParam } from "../core/repository/createRepository";
import type { FilterOption, SortOption } from "./BaseListRequest";
import type { PaginatedResponse } from "./PaginatedResponse";
import type { BaseResponse } from "./BaseResponse";

export type UseInfinitePaginationOptions<TQueryFnData, TData> = Omit<
  UseInfiniteQueryOptions<TQueryFnData, Error, TData, QueryKey, number>,
  "getNextPageParam" | "initialPageParam" | "queryKey" | "queryFn"
>;

export type ExtractQueryParams<T> = T extends (params: infer P, ...args: any[]) => any
  ? P extends RequestParam<unknown, unknown, infer TQuery>
    ? TQuery
    : never
  : never;

export type PaginationMethodKeys<T> = {
  [K in keyof T]: T[K] extends (...args: any[]) => Promise<BaseResponse<PaginatedResponse<any>>>
    ? K
    : never;
}[keyof T];

export type ParamsGetter<TParams> = (state: {
  search: string;
  sort: SortOption[];
  filter: FilterOption[];
  pagination: { page: number; pageSize: number };
}) => TParams;

export type ExtractPathParams<T> = T extends (params: infer P, ...args: any[]) => any
  ? P extends RequestParam<unknown, infer TPath>
    ? TPath
    : never
  : never;

export type ExtractBodyParams<T> = T extends (params: infer P, ...args: any[]) => any
  ? P extends RequestParam<infer TBody>
    ? TBody
    : never
  : never;

export type ReturnPaginatedData<T> = T extends (
  ...args: any[]
) => Promise<BaseResponse<PaginatedResponse<infer R>>>
  ? R
  : never;

export type UsePaginationOptions<TData> = Omit<
  UseQueryOptions<PaginatedResponse<TData>>,
  "queryKey" | "queryFn"
>;

export type ExtractFirstParams<T> = T extends (params: infer P, ...args: any[]) => any ? P : never;

export interface InfiniteData<TData, TPageParam = unknown> {
  pages: Array<TData>;
  pageParams: Array<TPageParam>;
}

export type ReturnData<T> = T extends (...args: any[]) => Promise<BaseResponse<infer R>>
  ? R
  : never;

export type FirstParam<T> = T extends (arg1: infer A, ...args: any[]) => any ? A : never;

export type ExtractMethod<T> = T extends (...args: any[]) => any ? T : never;

export type SindikaQueryOptions<TQueryFnData, TData> = Omit<
  UndefinedInitialDataOptions<TQueryFnData, BaseResponse, TData, QueryKey>,
  "queryKey" | "queryFn"
>;
```

---

## Type Explanations

### Request Types

#### BaseRequest\<T\>

A wrapper for request payloads sent to the API.

```typescript
interface BaseRequest<T> {
  data: T;
}
```

**Usage:**

```typescript
// In a custom repository method
const createUser = (
  { body: data }: RequestParam<BaseRequest<UserCreateRequest>>,
  option?: AxiosRequestConfig
) => http.post<BaseResponse>(`users/create`, data);
```

---

#### BaseListRequest

The structure for pagination/list query requests.

```typescript
interface BaseListRequest {
  search?: string; // Search text
  sort?: SortOption[]; // Sorting options
  pagination: Pagination; // Page info
  filter?: FilterOption[]; // Filter criteria
}
```

---

#### Pagination

Page information for request.

```typescript
interface Pagination {
  page: number; // Page number (1-indexed)
  pageSize: number; // Number of items per page
}
```

---

#### SortOption

Sorting option for list requests.

```typescript
interface SortOption {
  field: string; // Name of the field to sort by
  direction: string; // "asc" or "desc"
}
```

---

#### FilterOption

Filter option for list requests.

```typescript
interface FilterOption {
  field: string; // Name of the field to filter
  value: string; // Filter value
  operator: string; // Operator (e.g., "eq", "contains", "gt", "lt")
}
```

---

### Response Types

#### BaseResponse\<T\>

Sindika's standard API response format.

```typescript
interface BaseResponse<T = unknown> {
  data?: T; // Response data
  code: string; // Response code
  message: string; // Response message
  success: boolean; // Success flag
  error: ApiError<T>[]; // Array of errors
}
```

**Example of successful response:**

```json
{
  "success": true,
  "code": "200",
  "message": "Data retrieved successfully",
  "data": { "id": "1", "name": "Admin" },
  "error": []
}
```

**Example of error response:**

```json
{
  "success": false,
  "code": "400",
  "message": "Validation failed",
  "data": null,
  "error": [
    {
      "data": null,
      "errorDetails": {
        "formErrors": [],
        "fieldErrors": {
          "email": [{ "code": "invalid_email", "message": "Email is invalid" }]
        }
      }
    }
  ]
}
```

---

#### PaginatedResponse\<T\>

Response format for paginated data.

```typescript
interface PaginatedResponse<T> {
  items: T[]; // Array of items
  pagination: {
    page: number; // Current page
    pageSize: number; // Items per page
    totalItems: number; // Total item count
    totalPages: number; // Total page count
  };
}
```

**Example:**

```json
{
  "items": [
    { "id": "1", "name": "Role A" },
    { "id": "2", "name": "Role B" }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 10,
    "totalItems": 25,
    "totalPages": 3
  }
}
```

---

### Error Types

#### ApiError\<T\>

Wrapper for error responses.

```typescript
interface ApiError<T> {
  data: T;
  errorDetails: ErrorDetails;
}
```

---

#### ErrorDetails

Error details containing form-level and field-level errors.

```typescript
interface ErrorDetails {
  formErrors: FormError[]; // Form-level errors
  fieldErrors: Record<string, FieldError[]>; // Field-level errors (by field name)
}
```

---

#### FormError

Error that applies to the entire form.

```typescript
interface FormError {
  code: string; // Error code
  message: string; // Error message
}
```

---

#### FieldError

Error that applies to a specific field.

```typescript
interface FieldError {
  code: string; // Error code (e.g., "required", "min_length")
  message: string; // Error message
}
```

**Example usage for form validation:**

```typescript
const { mutate } = useCreate({
  resource: "user",
  selectMethod: "create",
  mutationOptions: {
    onError: (error) => {
      // Access field errors
      const fieldErrors = error.error[0]?.errorDetails.fieldErrors;

      if (fieldErrors.email) {
        form.setError("email", { message: fieldErrors.email[0].message });
      }
    }
  }
});
```

---

### Repository Types

#### CrudTypes\<TCreate, TUpdate, TResponse, TPaginated\>

Type mapping for CRUD operations in a repository. (Defined in `createRepository.ts`)

```typescript
type CrudTypes<TCreateRequest, TUpdateRequest, TItemResponse, TPaginationResponse> = {
  ItemResponse: TItemResponse;
  CreateRequest: TCreateRequest;
  UpdateRequest: TUpdateRequest;
  PaginationResponse: TPaginationResponse;
};
```

**Usage:**

```typescript
type UserRepository = CrudTypes<
  UserCreateRequest, // Type for create request body
  UserUpdateRequest, // Type for update request body
  UserResponse, // Type for single item response
  UserPaginatedItem // Type for item in pagination response
>;

const userRepository = createRepository<UserRepository>()({
  collection: "user",
  http: axios
});
```

---

#### RequestParam\<TBody, TPathParam, TQueryParam\>

Type for request parameters in repository methods. (Defined in `createRepository.ts`)

```typescript
type RequestParam<
  TBody = undefined,
  TPathParam = undefined,
  TQueryParam = undefined
> = (TQueryParam extends undefined ? {} : { queryParam: TQueryParam }) &
  (TPathParam extends undefined ? {} : { pathParam: TPathParam }) &
  (TBody extends undefined ? {} : { body: TBody });
```

**Usage examples:**

```typescript
// Body only
type CreateParams = RequestParam<{ name: string }>;
// Result: { body: { name: string } }

// PathParam only
type GetByIdParams = RequestParam<undefined, { id: string }>;
// Result: { pathParam: { id: string } }

// Body + pathParam
type UpdateParams = RequestParam<{ name: string }, { id: string }>;
// Result: { pathParam: { id: string }, body: { name: string } }

// All parameters
type ComplexParams = RequestParam<
  { name: string }, // body
  { id: string }, // pathParam
  { include: string[] } // queryParam
>;
// Result: { body: {...}, pathParam: {...}, queryParam: {...} }
```

---

### Utility Types

#### ReturnData\<T\>

Extracts the return data type from a repository method.

```typescript
type ReturnData<T> = T extends (...args: any[]) => Promise<BaseResponse<infer R>> ? R : never;
```

---

#### ExtractFirstParams\<T\>

Extracts the first parameter type from a repository method.

```typescript
type ExtractFirstParams<T> = T extends (params: infer P, ...args: any[]) => any ? P : never;
```

---

#### PaginationMethodKeys\<T\>

Extracts keys of methods that return `PaginatedResponse`.

```typescript
type PaginationMethodKeys<T> = {
  [K in keyof T]: T[K] extends (...args: any[]) => Promise<BaseResponse<PaginatedResponse<any>>>
    ? K
    : never;
}[keyof T];
```

---

#### ParamsGetter\<TParams\>

Function type for `getParams` in pagination hooks.

```typescript
type ParamsGetter<TParams> = (state: {
  search: string;
  sort: SortOption[];
  filter: FilterOption[];
  pagination: { page: number; pageSize: number };
}) => TParams;
```

**Usage:**

```typescript
usePaginationUrl({
  resource: "role",
  selectMethod: "getListPagination",
  // getParams receives state and returns params
  getParams: (state) => ({
    body: {
      search: state.search,
      sort: state.sort,
      filter: state.filter,
      pagination: state.pagination
    }
  })
});
```

---

#### SindikaQueryOptions\<TQueryFnData, TData\>

Custom query options type for Sindika hooks.

```typescript
type SindikaQueryOptions<TQueryFnData, TData> = Omit<
  UndefinedInitialDataOptions<TQueryFnData, BaseResponse, TData, QueryKey>,
  "queryKey" | "queryFn"
>;
```

---

#### UseInfinitePaginationOptions\<TQueryFnData, TData\>

Custom options type for infinite pagination hooks.

```typescript
type UseInfinitePaginationOptions<TQueryFnData, TData> = Omit<
  UseInfiniteQueryOptions<TQueryFnData, Error, TData, QueryKey, number>,
  "getNextPageParam" | "initialPageParam" | "queryKey" | "queryFn"
>;
```

---

#### InfiniteData\<TData, TPageParam\>

Type representing infinite query data structure.

```typescript
interface InfiniteData<TData, TPageParam = unknown> {
  pages: Array<TData>;
  pageParams: Array<TPageParam>;
}
```
