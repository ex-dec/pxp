# Pagination Hooks

Complete documentation for hooks that handle paginated data with TanStack Table integration.

## Overview

The library provides 3 pagination hooks for different scenarios:

| Hook                    | State Management        | Use Case                        |
| ----------------------- | ----------------------- | ------------------------------- |
| `usePaginationUrl`      | URL query params (nuqs) | List pages with shareable URLs  |
| `usePaginationInternal` | React useState          | Modals, dialogs, embedded lists |
| `useInfinitePagination` | React useState          | Infinite scroll / load more     |

---

## createUsePaginationUrl

A pagination hook with state stored in URL query parameters using the `nuqs` library. URLs are shareable and persistent on refresh.

### Setup

```typescript
import { createUsePaginationUrl } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const usePaginationUrl = createUsePaginationUrl(repositories);
```

### Parameters

```typescript
usePaginationUrl({
  resource: string;
  selectMethod: string;
  getParams: ParamsGetter<TParams>;
  prefix?: string;
  initialState?: InitialState;
  queryOptions?: SindikaQueryOptions;
})
```

| Parameter      | Type                    | Required | Description                                      |
| -------------- | ----------------------- | -------- | ------------------------------------------------ |
| `resource`     | `keyof Repositories`    | ✅       | Key of the registered repository                 |
| `selectMethod` | Pagination method key   | ✅       | Method that returns `PaginatedResponse`          |
| `getParams`    | `ParamsGetter<TParams>` | ✅       | Function to transform state to params            |
| `prefix`       | `string`                | ❌       | Prefix for URL params (for multiple tables)      |
| `initialState` | `object`                | ❌       | Initial state for pagination, sorting, filtering |
| `queryOptions` | `SindikaQueryOptions`   | ❌       | TanStack Query options                           |

### Return Value

```typescript
{
  // Data
  items: T[];                           // Array of items
  rowCount: number;                     // Total item count
  paginationResponse: BaseResponse;     // Full response
  queryKey: QueryKey;                   // Query key for cache

  // State
  search: string;                       // Current search value
  filtering: FilterOption[];            // Current filters

  // State Setters
  setSearch: (value: string) => void;   // Update search (resets to page 0)
  setFiltering: SetStateAction<FilterOption[]>;

  // TanStack Table Integration
  tableState: {
    sorting: ColumnSort[];
    pagination: { pageSize: number; pageIndex: number };
  };
  tableCallbacks: {
    onSortingChange: OnChangeFn<SortingState>;
    onPaginationChange: OnChangeFn<PaginationState>;
  };

  // Query State (from TanStack Query)
  isLoading: boolean;
  isFetching: boolean;
  isError: boolean;
  error: Error | null;
  refetch: () => Promise<...>;
}
```

### Usage Example

```tsx
import { usePaginationUrl } from "@/hooks/queries";

function RoleListPage() {
  const {
    items,
    rowCount,
    search,
    setSearch,
    isFetching,
    tableState: { sorting, pagination },
    tableCallbacks: { onSortingChange, onPaginationChange }
  } = usePaginationUrl({
    resource: "role",
    selectMethod: "getListPagination",
    getParams: (state) => ({
      body: {
        search: state.search,
        sort: state.sort,
        filter: state.filter,
        pagination: state.pagination
      }
    })
  });

  return (
    <div>
      <SearchInput value={search} onChange={setSearch} />

      <DataTable
        data={items}
        columns={columns}
        rowCount={rowCount}
        // TanStack Table state
        state={{ sorting, pagination }}
        onSortingChange={onSortingChange}
        onPaginationChange={onPaginationChange}
        manualSorting
        manualPagination
      />

      {isFetching && <LoadingOverlay />}
    </div>
  );
}
```

### URL Parameters Format

Default URL params:

| State     | URL Param | Example                                                         |
| --------- | --------- | --------------------------------------------------------------- |
| Page      | `page`    | `?page=2`                                                       |
| Page Size | `perPage` | `?perPage=20`                                                   |
| Search    | `search`  | `?search=admin`                                                 |
| Sort      | `sort`    | `?sort=[{"field":"name","direction":"asc"}]`                    |
| Filter    | `filter`  | `?filter=[{"field":"status","value":"active","operator":"eq"}]` |

### Multiple Tables with Prefix

For pages with multiple tables, use `prefix`:

```tsx
// Table 1: users
const usersTable = usePaginationUrl({
  prefix: "users_",
  resource: "user",
  selectMethod: "getListPagination",
  getParams: (state) => ({ body: state })
});
// URL: ?users_page=1&users_search=...

// Table 2: roles
const rolesTable = usePaginationUrl({
  prefix: "roles_",
  resource: "role",
  selectMethod: "getListPagination",
  getParams: (state) => ({ body: state })
});
// URL: ?roles_page=1&roles_search=...
```

---

## createUsePaginationInternal

A pagination hook with state stored in React useState. Suitable for modals, dialogs, or embedded lists where URL state is not needed.

### Setup

```typescript
import { createUsePaginationInternal } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const usePaginationInternal = createUsePaginationInternal(repositories);
```

### Parameters

```typescript
usePaginationInternal({
  resource: string;
  selectMethod: string;
  getParams: ParamsGetter<TParams>;
  initialState?: {
    pagination?: Partial<PaginationState>;
    filtering?: FilterOption[];
    sorting?: ColumnSort[];
  };
  queryOptions?: SindikaQueryOptions;
})
```

### Return Value

Same as `usePaginationUrl` except without `queryKey` and `prefix`.

### Usage Example

```tsx
function UserSelectModal({ onSelect }: Props) {
  const { items, rowCount, search, setSearch, tableState, tableCallbacks } = usePaginationInternal({
    resource: "user",
    selectMethod: "getListPagination",
    getParams: (state) => ({ body: state }),
    initialState: {
      pagination: { pageSize: 5 }, // Smaller page size for modal
      sorting: [{ id: "name", desc: false }]
    }
  });

  return (
    <Modal>
      <SearchInput value={search} onChange={setSearch} />
      <DataTable
        data={items}
        rowCount={rowCount}
        state={tableState}
        {...tableCallbacks}
        onRowClick={onSelect}
      />
    </Modal>
  );
}
```

---

## createUseInfinitePagination

A pagination hook for infinite scroll or "load more" patterns using TanStack Query's `useInfiniteQuery`.

### Setup

```typescript
import { createUseInfinitePagination } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const useInfinitePagination = createUseInfinitePagination(repositories);
```

### Parameters

```typescript
useInfinitePagination({
  resource: string;
  selectMethod: string;
  getParams: ParamsGetter<TParams>;
  queryOptions?: UseInfinitePaginationOptions;
})
```

### Return Value

```typescript
{
  // Data
  items: T[];                              // Flattened items from all pages
  rowCount: number;                        // Total items from first page
  infiniteData: InfiniteData;              // Raw infinite query data

  // State
  search: string;
  filtering: FilterOption[];
  setSearch: (value: string) => void;
  setFiltering: SetStateAction<FilterOption[]>;

  // Infinite Scroll
  loadMore: () => void;                    // Load next page
  hasNextPage: boolean;
  isFetchingNextPage: boolean;

  // Table Integration
  tableState: { sorting, pagination };
  tableCallbacks: { onSortingChange, onPaginationChange };

  // Query State
  isLoading: boolean;
  isFetching: boolean;
  isError: boolean;
  refetch: () => Promise<...>;
}
```

### Usage Example

```tsx
function ProductInfiniteList() {
  const { items, loadMore, hasNextPage, isFetchingNextPage, isLoading } = useInfinitePagination({
    resource: "product",
    selectMethod: "getListPagination",
    getParams: (state) => ({ body: state })
  });

  if (isLoading) return <Loading />;

  return (
    <div>
      <div className="grid grid-cols-3 gap-4">
        {items.map((product) => (
          <ProductCard key={product.id} product={product} />
        ))}
      </div>

      {hasNextPage && (
        <Button onClick={loadMore} disabled={isFetchingNextPage}>
          {isFetchingNextPage ? "Loading..." : "Load More"}
        </Button>
      )}
    </div>
  );
}
```

### With Intersection Observer

```tsx
import { useInView } from "react-intersection-observer";

function InfiniteScrollList() {
  const { items, loadMore, hasNextPage, isFetchingNextPage } = useInfinitePagination({
    resource: "notification",
    selectMethod: "getListPagination",
    getParams: (state) => ({ body: state })
  });

  const { ref, inView } = useInView();

  useEffect(() => {
    if (inView && hasNextPage && !isFetchingNextPage) {
      loadMore();
    }
  }, [inView, hasNextPage, isFetchingNextPage, loadMore]);

  return (
    <div>
      {items.map((item) => (
        <NotificationItem key={item.id} notification={item} />
      ))}

      {/* Trigger element */}
      <div ref={ref}>{isFetchingNextPage && <Spinner />}</div>
    </div>
  );
}
```

---

## usePaginationUrlState

A low-level hook for URL state management. Used internally by `usePaginationUrl` but can be used directly for custom implementations.

### Import

```typescript
import { usePaginationUrlState, type UsePaginationUrlProps } from "@sindika/query-toolkit";
```

### Parameters

```typescript
interface UsePaginationUrlProps {
  prefix?: string;
  initialState?: {
    pagination?: Partial<PaginationState>;
    filtering?: FilterOption[];
    sorting?: ColumnSort[];
  };
}
```

### Return Value

```typescript
{
  pageSize: number;
  pageIndex: number;
  setPagination: SetStateAction;
  search: string;
  setSearch: SetStateAction;
  filtering: FilterOption[];
  setFiltering: SetStateAction;
  rawSorting: SortOption[];
  setRawSorting: SetStateAction;
  pagination: { page: number; pageSize: number };  // 1-indexed page
  sorting: ColumnSort[];
}
```

---

## getParams Pattern

The `getParams` function receives the current state and must return params for the repository method:

```typescript
getParams: (state) => ({
  body: {
    search: state.search,
    sort: state.sort,
    filter: state.filter,
    pagination: state.pagination
  }
});
```

### State Object

```typescript
{
  search: string;                              // Current search term
  sort: SortOption[];                          // Array of sort options
  filter: FilterOption[];                      // Array of filter options
  pagination: { page: number; pageSize: number }; // 1-indexed page
}
```

### Custom Params Transformation

```typescript
// Adding additional filters
getParams: (state) => ({
  body: {
    ...state,
    filter: [
      ...state.filter,
      { field: "status", value: "active", operator: "eq" } // Always filter active
    ]
  }
});

// Sort transformation
getParams: (state) => ({
  body: {
    ...state,
    sort: state.sort.length > 0 ? state.sort : [{ field: "createdAt", direction: "desc" }] // Default sort
  }
});
```

---

## Query Options with Select

Transform response data before returning:

```typescript
const { items } = usePaginationUrl({
  resource: "role",
  selectMethod: "getListPagination",
  getParams: (state) => ({ body: state }),
  queryOptions: {
    select: (response) => ({
      ...response,
      data: response.data && {
        ...response.data,
        // Transform items
        items: response.data.items.map((item) => ({
          ...item,
          displayName: `${item.name} (${item.code})`
        }))
      }
    })
  }
});

// items now have displayName property
```

---

## createPaginationQueryOption

A factory for creating pagination query options. Useful for cache manipulation.

```typescript
import { createPaginationQueryOption } from "@sindika/query-toolkit";

const paginationQueryOption = createPaginationQueryOption(repositories);

const queryConfig = paginationQueryOption({
  resource: "role",
  selectMethod: "getListPagination",
  params: { body: { pagination: { page: 1, pageSize: 10 } } }
});

// Use for cache manipulation
queryClient.setQueryData(queryConfig.queryKey, newData);
```

---

## createInfiniteQueryOptions

A factory for creating infinite query options.

```typescript
import { createInfiniteQueryOptions } from "@sindika/query-toolkit";

const infiniteQueryOption = createInfiniteQueryOptions(repositories);

const queryConfig = infiniteQueryOption({
  resource: "product",
  selectMethod: "getListPagination",
  params: (pageParam) => ({
    body: { pagination: { page: pageParam, pageSize: 10 } }
  })
});

// Use for cache manipulation
queryClient.setQueryData(queryConfig.queryKey, infiniteData);
```
