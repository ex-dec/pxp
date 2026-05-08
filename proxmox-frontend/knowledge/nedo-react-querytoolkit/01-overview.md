# @sindika/query-toolkit (nedo.react.querytoolkit)

A TanStack Query wrapper library designed for Sindika applications. It provides a type-safe and standardized approach to handling API interactions with automatic CRUD operations, pagination, and state management.

## Features

- 🔒 **Type-Safe**: Full TypeScript support with strict typing for resources and methods
- 🚀 **CRUD Operations**: Automatic Create, Read, Update, Delete operations
- 📄 **Pagination**: Built-in pagination with TanStack Table integration
- 🔄 **Cache Management**: Smart invalidation and cache management
- 🎯 **Sindika Backend**: Designed for Sindika's standardized response format
- 🪝 **React Hooks**: Easy-to-use React hooks for all operations

## Installation

```bash
npm install @sindika/query-toolkit
```

## Peer Dependencies

This library requires the following peer dependencies:

```json
{
  "@tanstack/react-query": "^5.0.0",
  "@tanstack/react-table": "^8.0.0",
  "axios": "^1.10.0",
  "nuqs": "^2.0.0",
  "zod": "^4.0.0"
}
```

## Project Structure

```
nedo.react.querytoolkit/
├── index.ts                          # Main entry point, exports all public API
├── src/
│   ├── core/
│   │   ├── hooks/
│   │   │   └── usePaginationQueryParam.ts   # URL state management for pagination
│   │   ├── repository/
│   │   │   └── createRepository.ts          # Factory for creating repositories
│   │   └── tanstack-query/
│   │       ├── invalidation/
│   │       │   └── createInvalidation.ts    # Cache invalidation utilities
│   │       ├── mutation/
│   │       │   └── createUseMutationCreateUpdateDelete.ts  # Mutation hooks
│   │       ├── one/
│   │       │   ├── createQueryOption.ts     # Query options factory
│   │       │   └── createUseOne.ts          # Single resource query hook
│   │       └── pagination/
│   │           ├── createInfiniteQueryOptions.ts   # Infinite query options
│   │           ├── createPaginationQueryOption.ts  # Pagination query options
│   │           ├── createUseInfinitePagination.ts  # Infinite scroll hook
│   │           ├── createUsePaginationInternal.ts  # Pagination with useState
│   │           └── createUsePaginationUrl.ts       # Pagination with URL state
│   ├── types/
│   │   ├── ApiError.ts              # Error types
│   │   ├── BaseListRequest.ts       # Pagination request types
│   │   ├── BaseRequest.ts           # Base request wrapper
│   │   ├── BaseResponse.ts          # Standard response format
│   │   ├── PaginatedResponse.ts     # Paginated response format
│   │   └── TypeUtils.ts             # Type utility helpers
│   └── utils/
│       ├── paginationUtils.ts       # Sort conversion utilities
│       └── responseTransformer.ts   # Response transformation utilities
```

## Quick Start

### 1. Create a Repository

```typescript
import type { CrudTypes } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";

// Define types for entity
type RoleRepository = CrudTypes<
  RoleCreateRequest, // Request type for create
  RoleUpdateRequest, // Request type for update
  RoleResponse, // Response type for single item
  RolePaginatedItem // Response type for items in pagination
>;

// Create repository
export const roleRepository = createRepository<RoleRepository>()({
  collection: "role",
  http: AxiosSingleton.getInstance()
});
```

### 2. Register Repositories

```typescript
import { roleRepository } from "./role/roleRepository";
import { userRepository } from "./user/userRepository";

export const repositories = {
  role: roleRepository,
  user: userRepository
} as const;

export type AppRepositories = typeof repositories;
```

### 3. Create Hook Factories

```typescript
import { repositories } from "@/repository/repositories";
import {
  createUseOne,
  createQueryOption,
  createInvalidation,
  createUsePaginationUrl,
  createUsePaginationInternal,
  createUseMutationCreateUpdate
} from "@sindika/query-toolkit";

// Pagination hooks
export const usePaginationUrl = createUsePaginationUrl(repositories);
export const usePaginationInternal = createUsePaginationInternal(repositories);

// Single query hook
export const useOne = createUseOne(repositories);

// Mutation hooks
export const { useCreate, useDelete, useUpdate } = createUseMutationCreateUpdate(repositories);

// Cache invalidation
export const useInvalidation = createInvalidation(repositories);

// Query options (for advanced use cases)
export const appQueryOptions = createQueryOption(repositories);
```

### 4. Use in Components

```tsx
function RoleListPage() {
  const {
    items,
    rowCount,
    isFetching,
    tableState: { sorting, pagination },
    tableCallbacks: { onSortingChange, onPaginationChange }
  } = usePaginationUrl({
    resource: "role",
    selectMethod: "getListPagination",
    getParams: (state) => ({ body: state })
  });

  return (
    <DataTable
      data={items}
      sorting={sorting}
      pagination={pagination}
      rowCount={rowCount}
      onSortingChange={onSortingChange}
      onPaginationChange={onPaginationChange}
    />
  );
}
```

## Library Exports

```typescript
// Repository
export {
  createRepository,
  type CrudTypes,
  type RequestParam
} from "./src/core/repository/createRepository";

// Cache Invalidation
export { createInvalidation } from "./src/core/tanstack-query/invalidation/createInvalidation";

// Mutations
export { createUseMutationCreateUpdate } from "./src/core/tanstack-query/mutation/createUseMutationCreateUpdateDelete";

// Single Query
export { createQueryOption } from "./src/core/tanstack-query/one/createQueryOption";
export { createUseOne } from "./src/core/tanstack-query/one/createUseOne";

// Pagination
export { createInfiniteQueryOptions } from "./src/core/tanstack-query/pagination/createInfiniteQueryOptions";
export { createPaginationQueryOption } from "./src/core/tanstack-query/pagination/createPaginationQueryOption";
export { createUseInfinitePagination } from "./src/core/tanstack-query/pagination/createUseInfinitePagination";
export { createUsePaginationInternal } from "./src/core/tanstack-query/pagination/createUsePaginationInternal";
export { createUsePaginationUrl } from "./src/core/tanstack-query/pagination/createUsePaginationUrl";

// URL State Hook
export {
  usePaginationUrlState,
  type UsePaginationUrlProps
} from "./src/core/hooks/usePaginationQueryParam";

// Types
export type { ApiError, ErrorDetails, FieldError, FormError } from "./src/types/ApiError";
export type {
  BaseListRequest,
  FilterOption,
  Pagination,
  SortOption
} from "./src/types/BaseListRequest";
export type { BaseRequest } from "./src/types/BaseRequest";
export type { BaseResponse } from "./src/types/BaseResponse";
export type { PaginatedResponse } from "./src/types/PaginatedResponse";

// Utilities
export * from "./src/utils/responseTransformer";
```
