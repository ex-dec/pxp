# Query Hooks

Documentation for hooks used to fetch single resources.

## createUseOne

A factory function for creating a `useOne` hook to fetch single resources.

### Setup

```typescript
import { createUseOne } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const useOne = createUseOne(repositories);
```

---

## useOne

A hook for fetching a single resource from a repository method.

### Parameters

```typescript
useOne({
  resource: string;
  selectMethod: string;
  params?: RequestParam;
  queryOptions?: UseQueryOptions;
})
```

| Parameter      | Type                 | Required | Description                      |
| -------------- | -------------------- | -------- | -------------------------------- |
| `resource`     | `keyof Repositories` | ✅       | Key of the registered repository |
| `selectMethod` | method key           | ✅       | Method name to call              |
| `params`       | `RequestParam`       | ❌       | Parameters to pass to the method |
| `queryOptions` | `UseQueryOptions`    | ❌       | TanStack Query options           |

### Return Value

```typescript
{
  data: BaseResponse<T> | undefined;  // Response data
  isLoading: boolean;
  isPending: boolean;
  isFetching: boolean;
  isError: boolean;
  error: Error | null;
  refetch: () => Promise<...>;
  // ... other TanStack Query useQuery returns
}
```

### Usage Examples

#### Fetching by ID

```tsx
function RoleDetailPage({ roleId }: { roleId: string }) {
  const { data, isPending, isError } = useOne({
    resource: "role",
    selectMethod: "getSingle",
    params: { pathParam: { id: roleId } }
  });

  if (isPending) return <Loading />;
  if (isError) return <ErrorMessage />;

  const role = data?.data;

  return (
    <div>
      <h1>{role?.name}</h1>
      <p>{role?.description}</p>
    </div>
  );
}
```

---

#### Fetching Custom Methods

```typescript
// Repository with custom method
const authRepository = createRepository()({
  only: [],
  collection: "auth",
  http: axios,
  extraMethods: ({ http, collection }) => ({
    userInfo: (_: undefined, option?: AxiosRequestConfig) =>
      http.get<BaseResponse<UserInfo>>(`${collection}/userinfo`).then((e) => e.data)
  })
});

// Using useOne for custom method
function useCurrentUser() {
  return useOne({
    resource: "auth",
    selectMethod: "userInfo",
    params: undefined
  });
}

function ProfilePage() {
  const { data } = useCurrentUser();
  return <span>Welcome, {data?.data?.name}</span>;
}
```

---

#### With Query Options

```typescript
const { data, isPending } = useOne({
  resource: "role",
  selectMethod: "getSingle",
  params: { pathParam: { id: roleId } },
  queryOptions: {
    enabled: !!roleId, // Only fetch if roleId is defined
    staleTime: 5 * 60 * 1000, // Consider fresh for 5 minutes
    refetchOnWindowFocus: false,
    retry: 2,
    select: (response) => ({
      ...response,
      data: response.data
        ? {
            ...response.data,
            displayName: `${response.data.name} (${response.data.code})`
          }
        : undefined
    })
  }
});
```

---

## createQueryOption

A factory function for creating query options (useful for prefetching and cache manipulation).

### Setup

```typescript
import { createQueryOption } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const appQueryOptions = createQueryOption(repositories);
```

### Usage

```typescript
const queryConfig = appQueryOptions({
  resource: "role",
  selectMethod: "getSingle",
  params: { pathParam: { id: "123" } }
});

// Returns:
// {
//   queryKey: ["role", "getSingle", { pathParam: { id: "123" } }],
//   queryFn: () => roleRepository.getSingle({ pathParam: { id: "123" } })
// }
```

### Use Cases

#### Prefetching Data

```typescript
import { useQueryClient } from "@tanstack/react-query";

function RoleListItem({ role }: { role: RoleItem }) {
  const queryClient = useQueryClient();

  const handleMouseEnter = () => {
    // Prefetch detail on hover
    queryClient.prefetchQuery(
      appQueryOptions({
        resource: "role",
        selectMethod: "getSingle",
        params: { pathParam: { id: role.id } }
      })
    );
  };

  return (
    <Link to={`/roles/${role.id}`} onMouseEnter={handleMouseEnter}>
      {role.name}
    </Link>
  );
}
```

---

#### Cache Manipulation

```typescript
import { useQueryClient } from "@tanstack/react-query";

function useOptimisticUpdate() {
  const queryClient = useQueryClient();

  const updateRoleInCache = (roleId: string, updates: Partial<Role>) => {
    const queryConfig = appQueryOptions({
      resource: "role",
      selectMethod: "getSingle",
      params: { pathParam: { id: roleId } }
    });

    queryClient.setQueryData(queryConfig.queryKey, (old: BaseResponse<Role>) => ({
      ...old,
      data: { ...old.data, ...updates }
    }));
  };

  return { updateRoleInCache };
}
```

---

#### Initial Data from Cache

```typescript
function RoleEditPage({ roleId }: { roleId: string }) {
  const queryClient = useQueryClient();

  const { data } = useOne({
    resource: "role",
    selectMethod: "getSingle",
    params: { pathParam: { id: roleId } },
    queryOptions: {
      initialData: () => {
        // Use cached data from list if available
        const cachedList = queryClient.getQueryData<BaseResponse<PaginatedResponse<Role>>>([
          "role",
          "pagination",
          "getListPagination"
        ]);

        const cachedRole = cachedList?.data?.items.find((r) => r.id === roleId);

        if (cachedRole) {
          return { success: true, data: cachedRole, code: "200", message: "", error: [] };
        }
        return undefined;
      }
    }
  });
}
```

---

## Query Key Structure

`useOne` and `createQueryOption` generate query keys with the following structure:

```typescript
[resource, selectMethod, params];
```

**Examples:**

```typescript
// getSingle with id
["role", "getSingle", { pathParam: { id: "123" } }][
  // Custom method without params
  ("auth", "userInfo", undefined)
][
  // Custom method with query params
  ("user", "search", { queryParam: { q: "john" } })
];
```

---

## Error Handling

```tsx
function RoleDetail({ roleId }: { roleId: string }) {
  const { data, isError, error } = useOne({
    resource: "role",
    selectMethod: "getSingle",
    params: { pathParam: { id: roleId } }
  });

  if (isError) {
    // error is the axios error or thrown error
    return <ErrorMessage message={error.message} />;
  }

  // Check API-level error
  if (data && !data.success) {
    return <ErrorMessage message={data.message} />;
  }

  return <RoleContent role={data?.data} />;
}
```
