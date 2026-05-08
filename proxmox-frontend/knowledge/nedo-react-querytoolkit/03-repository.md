# Repository Pattern

Complete documentation for `createRepository` - the factory function for creating repositories with CRUD operations and custom methods.

## createRepository\<T\>()

A factory function for creating a strongly-typed repository.

### Signature

```typescript
function createRepository<T extends CrudTypes<any, any, any, any>>(): <
  Only extends CrudMethod[] | undefined = undefined,
  Extra extends Record<string, RepoMethod<any, any>> = {}
>(
  config: CreateRepositoryParams<Only, Extra>
) => SelectMethods<T, Only> & Extra;
```

### Type Parameters

| Parameter | Description                                                            |
| --------- | ---------------------------------------------------------------------- |
| `T`       | Type that extends `CrudTypes<TCreate, TUpdate, TResponse, TPaginated>` |

### Configuration Options

```typescript
interface CreateRepositoryParams<Only, Extra> {
  collection: string; // API collection/endpoint name
  http: AxiosInstance; // Axios instance
  only?: CrudMethod[]; // (Optional) Include only specific methods
  extraMethods?: ExtraMethodFactory; // (Optional) Additional custom methods
}
```

---

## Built-in CRUD Methods

A repository created with `createRepository` has 5 default CRUD methods:

### 1. create

Creates a new item.

```typescript
create: (params: RequestParam<TCreateRequest>, options?: AxiosRequestConfig) =>
  Promise<BaseResponse>;
```

**API Endpoint:** `POST /{collection}/create`

**Request Body:**

```json
{
  "data": {
    /* TCreateRequest */
  }
}
```

---

### 2. getSingle

Retrieves a single item by ID.

```typescript
getSingle: (params: RequestParam<undefined, { id: string }>, options?: AxiosRequestConfig) =>
  Promise<BaseResponse<TItemResponse>>;
```

**API Endpoint:** `GET /{collection}/get/{id}`

---

### 3. getListPagination

Retrieves a paginated list of items.

```typescript
getListPagination: (params: RequestParam<BaseListRequest>, options?: AxiosRequestConfig) =>
  Promise<BaseResponse<PaginatedResponse<TPaginationResponse>>>;
```

**API Endpoint:** `POST /{collection}/pagination`

**Request Body:**

```json
{
  "data": {
    "search": "keyword",
    "sort": [{ "field": "name", "direction": "asc" }],
    "filter": [{ "field": "status", "value": "active", "operator": "eq" }],
    "pagination": { "page": 1, "pageSize": 10 }
  }
}
```

---

### 4. update

Updates an item by ID.

```typescript
update: (params: RequestParam<TUpdateRequest, { id: string }>, options?: AxiosRequestConfig) =>
  Promise<BaseResponse>;
```

**API Endpoint:** `PUT /{collection}/update/{id}`

**Request Body:**

```json
{
  "data": {
    /* TUpdateRequest */
  }
}
```

---

### 5. delete

Deletes an item by ID.

```typescript
delete: (params: RequestParam<undefined, { id: string }>, options?: AxiosRequestConfig)
  => Promise<BaseResponse>
```

**API Endpoint:** `DELETE /{collection}/delete/{id}`

---

## Usage Examples

### Basic Repository (Full CRUD)

```typescript
import type { CrudTypes } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import axios from "axios";

// 1. Define response/request types
interface RoleResponse {
  id: string;
  name: string;
  description: string;
  createdAt: string;
}

interface RoleCreateRequest {
  name: string;
  description?: string;
}

interface RoleUpdateRequest {
  name?: string;
  description?: string;
}

// Item in pagination response (can be same or different from RoleResponse)
interface RolePaginatedItem {
  id: string;
  name: string;
}

// 2. Define CrudTypes
type RoleRepository = CrudTypes<
  RoleCreateRequest,
  RoleUpdateRequest,
  RoleResponse,
  RolePaginatedItem
>;

// 3. Create repository
export const roleRepository = createRepository<RoleRepository>()({
  collection: "role",
  http: axios
});

// Repository has all 5 CRUD methods:
// - roleRepository.create()
// - roleRepository.getSingle()
// - roleRepository.getListPagination()
// - roleRepository.update()
// - roleRepository.delete()
```

---

### Selective CRUD Methods (only)

Use `only` to include only specific methods:

```typescript
type ReadOnlyRepository = CrudTypes<never, never, RoleResponse, RolePaginatedItem>;

export const roleReadOnlyRepository = createRepository<ReadOnlyRepository>()({
  collection: "role",
  http: axios,
  only: ["getSingle", "getListPagination"] // Only read methods
});

// Repository only has:
// - roleReadOnlyRepository.getSingle()
// - roleReadOnlyRepository.getListPagination()
```

**CrudMethod values:**

- `"create"`
- `"getSingle"`
- `"getListPagination"`
- `"update"`
- `"delete"`

---

### Custom Methods (extraMethods)

Add custom methods with `extraMethods`:

```typescript
import type { AxiosRequestConfig } from "axios";
import type { RequestParam, BaseResponse } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";

interface FilterItem {
  id: string;
  name: string;
  code: string;
}

interface UserInfoResponse {
  id: string;
  email: string;
  roles: string[];
}

export const authRepository = createRepository()({
  only: [], // Disable all default CRUD methods
  collection: "auth",
  http: axios,
  extraMethods: ({ http, collection }) => ({
    // Method without parameters
    userInfo: (_: undefined, option?: AxiosRequestConfig) =>
      http
        .get<BaseResponse<UserInfoResponse>>(`${collection}/userinfo`, {
          signal: option?.signal
        })
        .then((e) => e.data),

    // Method with body parameter
    login: (
      { body }: RequestParam<{ email: string; password: string }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .post<BaseResponse<{ token: string }>>(`${collection}/token`, body, {
          signal: option?.signal
        })
        .then((e) => e.data),

    // Method with path parameter
    getPermissions: (
      { pathParam }: RequestParam<undefined, { roleId: string }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .get<BaseResponse<string[]>>(`${collection}/permissions/${pathParam.roleId}`, {
          signal: option?.signal
        })
        .then((e) => e.data),

    // Method with query parameter
    search: (
      { queryParam }: RequestParam<undefined, undefined, { q: string; limit?: number }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .get<BaseResponse<UserInfoResponse[]>>(`${collection}/search`, {
          params: queryParam,
          signal: option?.signal
        })
        .then((e) => e.data)
  })
});

// Usage:
// authRepository.userInfo(undefined)
// authRepository.login({ body: { email: "...", password: "..." } })
// authRepository.getPermissions({ pathParam: { roleId: "123" } })
// authRepository.search({ queryParam: { q: "john", limit: 10 } })
```

---

### Mixed Repository

Combining CRUD methods and custom methods:

```typescript
type UserRepository = CrudTypes<
  UserCreateRequest,
  UserUpdateRequest,
  UserResponse,
  UserPaginatedItem
>;

export const userRepository = createRepository<UserRepository>()({
  collection: "user",
  http: axios,
  // Default: all CRUD available
  extraMethods: ({ http, collection }) => ({
    // Custom: get user by email
    getByEmail: (
      { pathParam }: RequestParam<undefined, { email: string }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .get<BaseResponse<UserResponse>>(`${collection}/by-email/${pathParam.email}`, {
          signal: option?.signal
        })
        .then((e) => e.data),

    // Custom: bulk delete
    bulkDelete: ({ body }: RequestParam<{ ids: string[] }>, option?: AxiosRequestConfig) =>
      http
        .post<BaseResponse>(`${collection}/bulk-delete`, body, {
          signal: option?.signal
        })
        .then((e) => e.data)
  })
});

// Repository has:
// - userRepository.create()
// - userRepository.getSingle()
// - userRepository.getListPagination()
// - userRepository.update()
// - userRepository.delete()
// - userRepository.getByEmail()
// - userRepository.bulkDelete()
```

---

## Registering Repositories

After creating repositories, register them in a single object for use with hook factories:

```typescript
// repositories/index.ts
import { authRepository } from "./auth/authRepository";
import { roleRepository } from "./role/roleRepository";
import { userRepository } from "./user/userRepository";
import { profileRepository } from "./profile/profileRepository";

export const repositories = {
  auth: authRepository,
  role: roleRepository,
  user: userRepository,
  profile: profileRepository
} as const;

// Export type for type inference
export type AppRepositories = typeof repositories;
```

**Important:** Use `as const` to ensure correct type inference in hooks.

---

## API Endpoint Conventions

This library follows these endpoint conventions:

| Operation  | HTTP Method | Endpoint Pattern            |
| ---------- | ----------- | --------------------------- |
| Create     | POST        | `/{collection}/create`      |
| Get Single | GET         | `/{collection}/get/{id}`    |
| Get List   | POST        | `/{collection}/pagination`  |
| Update     | PUT         | `/{collection}/update/{id}` |
| Delete     | DELETE      | `/{collection}/delete/{id}` |

If your backend has different conventions, use `extraMethods` to define custom endpoints.
