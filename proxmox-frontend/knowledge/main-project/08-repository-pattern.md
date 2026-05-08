# Repository Pattern

This document covers the repository pattern implementation using `@sindika/query-toolkit`.

## Overview

Repositories provide a type-safe data access layer:

- Standard CRUD operations generated automatically
- Custom methods for specialized endpoints
- Integration with TanStack React Query via hooks

## Creating a Repository

### Basic Repository

```typescript
// src/repository/user/userRepository.ts
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import type { UserCreateRequest } from "@/types/user/UserCreateRequest";
import type { UserUpdateRequest } from "@/types/user/UserUpdateRequest";
import type { UserResponse } from "@/types/user/UserResponse";
import type { UserPaginatedResponse } from "@/types/user/UserPaginatedResponse";
import { createRepository, type CrudTypes } from "@sindika/query-toolkit";

// Define CRUD types
type UserRepository = CrudTypes<
  UserCreateRequest, // Create request body
  UserUpdateRequest, // Update request body
  UserResponse, // Single entity response
  UserPaginatedResponse // Paginated list item
>;

export const userRepository = createRepository<UserRepository>()({
  collection: "user",
  http: AxiosSingleton.getInstance()
});
```

### Repository with Extra Methods

```typescript
// src/repository/user/userRepository.ts
import {
  createRepository,
  type BaseListRequest,
  type BaseResponse,
  type CrudTypes,
  type PaginatedResponse,
  type RequestParam
} from "@sindika/query-toolkit";
import type { AxiosRequestConfig } from "axios";

type UserRepository = CrudTypes<
  UserCreateRequest,
  UserUpdateRequest,
  UserResponse,
  UserPaginatedResponse
>;

export const userRepository = createRepository<UserRepository>()({
  collection: "user",
  http: AxiosSingleton.getInstance(),
  extraMethods: ({ http, collection }) => ({
    // Custom method: Get user's role profile
    getRoleProfile: (
      { pathParam }: RequestParam<undefined, { id: string }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .get<
          BaseResponse<UserRoleResponse>
        >(`${collection}/get/${pathParam.id}/role-profile`, { signal: option?.signal })
        .then((e) => e.data),

    // Custom method: Get user's page access (paginated)
    getUserPageAccessListPagination: (
      { body: data, pathParam }: RequestParam<BaseListRequest, { id: string }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .post<
          BaseResponse<PaginatedResponse<UserPageAccessPaginatedResponse>>
        >(`${collection}/page-access/${pathParam.id}/pagination`, { data }, { signal: option?.signal })
        .then((e) => e.data),

    // Custom method: Get user's custom events
    getUserCustomEventListPagination: (
      { body: data, pathParam }: RequestParam<BaseListRequest, { id: string; pageId: string }>,
      option?: AxiosRequestConfig
    ) =>
      http
        .post<
          BaseResponse<PaginatedResponse<UserCustomEventPaginatedResponse>>
        >(`${collection}/page-access/${pathParam.id}/custom-event/${pathParam.pageId}/pagination`, { data }, { signal: option?.signal })
        .then((e) => e.data)
  })
});
```

## Repository Registry

All repositories are registered in a central location:

```typescript
// src/repository/repositories.ts
import { authRepository } from "./auth/authRepository";
import { menuRepository } from "./menu/menuRepository";
import { userRepository } from "./user/userRepository";
import { roleRepository } from "./role/roleRepository";
import { fileRepository } from "./file/fileRepository";
// ... more imports

export const repositories = {
  // Authentication
  auth: authRepository,
  authManual: authManualRepository,

  // User management
  user: userRepository,
  role: roleRepository,
  menu: menuRepository,

  // File handling
  file: fileRepository,

  // Master data
  province: provinceRepository,
  city: cityRepository,
  district: districtRepository

  // Add all repositories here...
} as const;

export type AppRepositories = typeof repositories;
export type UppercaseRepositoryKeys = Uppercase<keyof AppRepositories>;
```

## Standard CRUD Methods

`createRepository` generates these methods automatically:

| Method              | HTTP   | Endpoint                   | Description            |
| ------------------- | ------ | -------------------------- | ---------------------- |
| `create`            | POST   | `/{collection}`            | Create new entity      |
| `update`            | PUT    | `/{collection}/{id}`       | Update existing entity |
| `delete`            | DELETE | `/{collection}/{id}`       | Delete entity          |
| `getOne`            | GET    | `/{collection}/{id}`       | Get single entity      |
| `getList`           | GET    | `/{collection}`            | Get all entities       |
| `getListPagination` | POST   | `/{collection}/pagination` | Get paginated list     |

## Type Definitions

### Request Types

```typescript
// src/types/user/UserCreateRequest.ts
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

// src/types/user/UserUpdateRequest.ts
export interface UserUpdateRequest {
  id: string;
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

### Response Types

```typescript
// src/types/user/UserResponse.ts
import type { ZoneResponse } from "../zone/ZoneResponse";
import type { EmployeeResponse } from "../employee/EmployeeResponse";

export interface UserResponse {
  id: string;
  name: string;
  email: string;
  image: string;
  isSuper: boolean;
  username: string;
  zone: ZoneResponse | null;
  employee: EmployeeResponse | null;
  language: LanguageResponse | null;
  developer: DeveloperResponse | null;
}

// src/types/user/UserPaginatedResponse.ts
export interface UserPaginatedResponse {
  id: string;
  name: string;
  email: string;
  isSuper: boolean;
  username: string;
  zoneName: string | null;
  employeeName: string | null;
}
```

## RequestParam Type

For methods with path parameters:

```typescript
import type { RequestParam } from "@sindika/query-toolkit";

// RequestParam<TBody, TPathParam>
type GetOneParam = RequestParam<undefined, { id: string }>;
type UpdateParam = RequestParam<UserUpdateRequest, { id: string }>;
type CustomParam = RequestParam<BaseListRequest, { id: string; pageId: string }>;
```

## File Upload Repository

```typescript
// src/repository/file/fileRepository.ts
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import {
  createRepository,
  type CrudTypes,
  type RequestParam,
  type BaseResponse
} from "@sindika/query-toolkit";

type FileRepository = CrudTypes<never, never, FileResponse, never>;

export const fileRepository = createRepository<FileRepository>()({
  collection: "file",
  http: AxiosSingleton.getInstance(),
  extraMethods: ({ http, collection }) => ({
    upload: ({ body }: RequestParam<FormData, {}>) => {
      const formDataHttp = AxiosSingleton.formDataInstance();
      return formDataHttp
        .post<BaseResponse<FileUploadResponse>>(`${collection}/upload`, body)
        .then((e) => e.data);
    },

    download: ({ pathParam }: RequestParam<undefined, { id: string }>) =>
      AxiosSingleton.octetStreamInstance()
        .get(`${collection}/download/${pathParam.id}`, { responseType: "blob" })
        .then((e) => e.data)
  })
});
```

## Auth Repository

```typescript
// src/repository/auth/authRepository.ts
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import {
  createRepository,
  type CrudTypes,
  type BaseResponse,
  type RequestParam
} from "@sindika/query-toolkit";
import type { LoginResponse } from "@/types/auth/LoginResponse";
import type { UserInfoResponse } from "@/types/auth/UserInfoResponse";

type AuthRepository = CrudTypes<never, never, never, never>;

export const authRepository = createRepository<AuthRepository>()({
  collection: "auth",
  http: AxiosSingleton.getNoAuthInstance(), // No auth for login
  extraMethods: ({ http, collection }) => ({
    ssoCallback: ({ body }: RequestParam<{ code: string }, {}>) =>
      http
        .post<BaseResponse<LoginResponse>>(`${collection}/sso/callback`, body)
        .then((e) => e.data),

    getUserInfo: (_: RequestParam<undefined, {}>, option?) =>
      AxiosSingleton.getInstance() // Auth required
        .get<BaseResponse<UserInfoResponse>>(`${collection}/user-info`, { signal: option?.signal })
        .then((e) => e.data)
  })
});
```

## Naming Conventions

| Item                | Convention              | Example             |
| ------------------- | ----------------------- | ------------------- |
| Repository file     | `{entity}Repository.ts` | `userRepository.ts` |
| Repository variable | `{entity}Repository`    | `userRepository`    |
| Collection name     | lowercase entity        | `"user"`            |
| Registry key        | camelCase               | `user`, `userType`  |

## Best Practices

1. **One repository per entity** - Keep repositories focused
2. **Use typed RequestParam** - For type-safe path parameters
3. **Return transformed data** - Always `.then((e) => e.data)` for consistent types
4. **Use extraMethods** - For non-standard endpoints
5. **Register all repositories** - In `repositories.ts` for hook access
6. **Keep type definitions separate** - In `types/{entity}/` folder
