# Type Definitions

This document covers TypeScript type patterns and organization.

## Overview

Types are organized by entity in the `types/` folder:

- Request types for API calls
- Response types for API responses
- Schema types for form validation
- Utility types for common patterns

## Type Organization

```
types/
├── [entity-name]/
│   ├── [Entity]CreateRequest.ts    # Create payload
│   ├── [Entity]UpdateRequest.ts    # Update payload
│   ├── [Entity]Response.ts         # Single entity response
│   └── [Entity]PaginatedResponse.ts # List item type
├── enum/
│   └── StatusEnum.ts               # Enum definitions
├── component-interface/
│   └── ComponentProps.ts           # Shared component types
└── tanstack.d.ts                   # TanStack Query extensions
```

## Request Types

### Create Request

```typescript
// types/user/UserCreateRequest.ts
export interface UserCreateRequest {
  name: string;
  email: string;
  image: string | null;
  isSuper: boolean;
  zoneId: string | null;
  employeeId: string | null;
  languageId: string | null;
  developerId: string | null;
}
```

### Update Request

```typescript
// types/user/UserUpdateRequest.ts
export interface UserUpdateRequest {
  id: string; // Required for update
  name: string;
  email: string;
  image: string | null;
  isSuper: boolean;
  zoneId: string | null;
  employeeId: string | null;
  languageId: string | null;
  developerId: string | null;
}
```

### Notes

- Use `null` for optional reference fields (not `undefined`)
- Update request includes `id` field
- Match API contract exactly

## Response Types

### Single Entity Response

```typescript
// types/user/UserResponse.ts
import type { ZoneResponse } from "../zone/ZoneResponse";
import type { EmployeeResponse } from "../employee/EmployeeResponse";
import type { LanguageResponse } from "../language/LanguageResponse";
import type { DeveloperResponse } from "../developer/DeveloperResponse";

export interface UserResponse {
  id: string;
  name: string;
  email: string;
  image: string;
  isSuper: boolean;
  username: string;
  zone: ZoneResponse | null; // Nested object
  employee: EmployeeResponse | null; // Nested object
  language: LanguageResponse | null;
  developer: DeveloperResponse | null;
}
```

### Paginated Response (List Item)

```typescript
// types/user/UserPaginatedResponse.ts
export interface UserPaginatedResponse {
  id: string;
  name: string;
  email: string;
  isSuper: boolean;
  username: string;
  zoneName: string | null; // Flattened for tables
  employeeName: string | null; // Flattened for tables
}
```

### Notes

- Full response includes nested objects
- Paginated response has flattened fields for efficiency
- Both include `id` for actions

## Base Types

### From @sindika/query-toolkit

```typescript
import type {
  BaseResponse,
  PaginatedResponse,
  BaseListRequest,
  CrudTypes,
  RequestParam
} from "@sindika/query-toolkit";

// BaseResponse wraps all API responses
interface BaseResponse<T = unknown> {
  success: boolean;
  message: string;
  code: string;
  error: ApiError[];
  data?: T;
}

// PaginatedResponse for list endpoints
interface PaginatedResponse<T> {
  content: T[];
  totalElements: number;
  totalPages: number;
  pageNumber: number;
  pageSize: number;
}

// BaseListRequest for pagination
interface BaseListRequest {
  search?: string;
  pageNumber: number;
  pageSize: number;
  sortField?: string;
  sortOrder?: "asc" | "desc";
}

// CrudTypes for repository definition
type CrudTypes<TCreate, TUpdate, TResponse, TPaginated>;

// RequestParam for method parameters
type RequestParam<TBody, TPathParam>;
```

## Repository Type Definition

```typescript
import { createRepository, type CrudTypes } from "@sindika/query-toolkit";
import type { UserCreateRequest } from "@/types/user/UserCreateRequest";
import type { UserUpdateRequest } from "@/types/user/UserUpdateRequest";
import type { UserResponse } from "@/types/user/UserResponse";
import type { UserPaginatedResponse } from "@/types/user/UserPaginatedResponse";

// Define CRUD types for repository
type UserRepository = CrudTypes<
  UserCreateRequest, // Body for create
  UserUpdateRequest, // Body for update
  UserResponse, // Response for getOne
  UserPaginatedResponse // Item type for pagination
>;

export const userRepository = createRepository<UserRepository>()({
  collection: "user",
  http: AxiosSingleton.getInstance()
});
```

## Schema Types

### Extracting Types from Schemas

```typescript
import { s, type SindikaValidator } from "@sindika/validation";

export const createUserSchema = (intl: IntlShape) => {
  return s.object({
    name: s.string().min(1).mandatory(),
    email: s.string().email().mandatory(),
    isSuper: s.boolean()
  });
};

// Extract output type from schema
export type CreateUserSchemaType = SindikaValidator.Output<ReturnType<typeof createUserSchema>>;

// Result type:
// {
//   name: string;
//   email: string;
//   isSuper: boolean;
// }
```

## Enum Types

```typescript
// types/enum/StatusEnum.ts
export enum StatusEnum {
  ACTIVE = "ACTIVE",
  INACTIVE = "INACTIVE",
  PENDING = "PENDING"
}

// Usage in interface
export interface EntityResponse {
  id: string;
  status: StatusEnum;
}

// Status type as union
export type Status = "ACTIVE" | "INACTIVE" | "PENDING";
```

## Component Props Types

```typescript
// types/component-interface/TableProps.ts
import type { ColumnDef, SortingState, PaginationState } from "@tanstack/react-table";

export interface DataGridProps<T> {
  data: T[];
  columns: ColumnDef<T>[];
  sorting: SortingState;
  pagination: PaginationState;
  rowCount: number;
  isLoading: boolean;
  onSortingChange: (sorting: SortingState) => void;
  onPaginationChange: (pagination: PaginationState) => void;
}
```

## Utility Types

### Common Patterns

```typescript
// Make all properties nullable
type Nullable<T> = { [K in keyof T]: T[K] | null };

// Pick specific fields
type UserBasic = Pick<UserResponse, "id" | "name" | "email">;

// Omit fields
type UserWithoutId = Omit<UserCreateRequest, "id">;

// Partial (all optional)
type UserUpdate = Partial<UserCreateRequest> & { id: string };

// Required fields
type RequiredUser = Required<UserCreateRequest>;
```

### Extract Response Data

```typescript
import type { UseQueryOptions } from "@tanstack/react-query";

// Extract data type from query options
export type ExtractBaseResponse<T> =
  T extends UseQueryOptions<infer TData, any, any, any> ? TData : never;
```

## TanStack Extensions

```typescript
// types/tanstack.d.ts
import "@tanstack/react-table";

declare module "@tanstack/react-table" {
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  interface ColumnMeta<TData extends RowData, TValue> {
    headerClassName?: string;
    cellClassName?: string;
  }
}
```

## Type Naming Conventions

| Type            | Naming Pattern               | Example                 |
| --------------- | ---------------------------- | ----------------------- |
| Create request  | `{Entity}CreateRequest`      | `UserCreateRequest`     |
| Update request  | `{Entity}UpdateRequest`      | `UserUpdateRequest`     |
| Single response | `{Entity}Response`           | `UserResponse`          |
| List item       | `{Entity}PaginatedResponse`  | `UserPaginatedResponse` |
| Schema output   | `{Action}{Entity}SchemaType` | `CreateUserSchemaType`  |
| Repository type | `{Entity}Repository`         | `UserRepository`        |
| Props interface | `{Component}Props`           | `DataGridProps`         |
| Enum            | `{Name}Enum`                 | `StatusEnum`            |

## Best Practices

1. **Keep types close to usage** - Entity types in `types/entity/`
2. **Separate request/response** - Don't mix API directions
3. **Use strict null checks** - Explicit `null` rather than `undefined`
4. **Import types with `type`** - `import type { ... }`
5. **Extract schema types** - Use `SindikaValidator.Output<...>`
6. **Match API contracts** - Types should mirror backend DTOs
7. **Document complex types** - Add JSDoc for clarity

```typescript
/**
 * User entity response from API
 * @property zone - User's assigned zone (null if unassigned)
 */
export interface UserResponse {
  id: string;
  name: string;
  zone: ZoneResponse | null;
}
```
