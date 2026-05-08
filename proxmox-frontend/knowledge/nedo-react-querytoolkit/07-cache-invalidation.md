# Cache Invalidation

Documentation for cache management utilities using `createInvalidation`.

## createInvalidation

A factory function for creating a hook that manages cache invalidation, reset, and prefetch operations.

### Setup

```typescript
import { createInvalidation } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const useInvalidation = createInvalidation(repositories);
```

---

## useInvalidation Hook

A hook that returns methods for cache management.

### Return Methods

```typescript
const invalidation = useInvalidation();

// invalidation contains:
{
  invalidateOne,        // Invalidate single query
  invalidatePagination, // Invalidate pagination query
  invalidateInfinite,   // Invalidate infinite query
  invalidateResource,   // Invalidate all queries for a resource
  invalidateMethod,     // Invalidate all queries for a method
  resetOne,             // Remove single query from cache
  resetPagination,      // Remove pagination query from cache
  resetInfinite,        // Remove infinite query from cache
  prefetchOne,          // Prefetch single query
}
```

---

## Invalidation Methods

### invalidateOne

Invalidates a single query cache. The query will be refetched if there is an active observer.

```typescript
invalidation.invalidateOne({
  resource: "role",
  selectMethod: "getSingle",
  params: { pathParam: { id: "123" } } // Optional - specific params
});
```

**Use Cases:**

- After updating a single item
- After related data changes

---

### invalidatePagination

Invalidates a pagination query cache.

```typescript
invalidation.invalidatePagination({
  resource: "role",
  selectMethod: "getListPagination",
  params: { body: { pagination: { page: 1, pageSize: 10 } } } // Optional
});
```

**Without params:** Invalidates all pagination queries for that resource + method.

**With params:** Invalidates only queries with matching params.

---

### invalidateInfinite

Invalidates an infinite scroll query cache.

```typescript
invalidation.invalidateInfinite({
  resource: "notification",
  selectMethod: "getListPagination"
});
```

---

### invalidateResource

Invalidates ALL queries for a given resource.

```typescript
// Invalidate all queries with keys starting with "role"
invalidation.invalidateResource("role");

// This will invalidate:
// ["role", "getSingle", ...]
// ["role", "pagination", ...]
// ["role", "getFilter", ...]
```

**Use Cases:**

- After logout
- After major data changes
- Refreshing all entity-related data

---

### invalidateMethod

Invalidates all queries for a specific resource + method (regardless of params).

```typescript
invalidation.invalidateMethod({
  resource: "user",
  selectMethod: "getSingle"
});

// Invalidates all:
// ["user", "getSingle", { id: "1" }]
// ["user", "getSingle", { id: "2" }]
// ["user", "getSingle", { id: "3" }]
// etc.
```

---

## Reset Methods

Reset methods **remove** queries from cache (not just mark them as stale).

### resetOne

```typescript
invalidation.resetOne({
  resource: "role",
  selectMethod: "getSingle",
  params: { pathParam: { id: "123" } }
});
```

---

### resetPagination

```typescript
invalidation.resetPagination({
  resource: "role",
  selectMethod: "getListPagination"
});
```

---

### resetInfinite

```typescript
invalidation.resetInfinite({
  resource: "notification",
  selectMethod: "getListPagination"
});
```

---

## Prefetch Method

### prefetchOne

Prefetches a query before it is needed.

```typescript
invalidation.prefetchOne({
  resource: "role",
  selectMethod: "getSingle",
  params: { pathParam: { id: "123" } },
  staleTime: 60000 // Optional - consider fresh for 1 minute
});
```

**Use Cases:**

- Prefetch on hover
- Prefetch in route loader
- Prefetch related data

---

## Usage Examples

### After Create

```typescript
const invalidation = useInvalidation();

const { mutate } = useCreate({
  resource: "role",
  selectMethod: "create",
  mutationOptions: {
    onSuccess: () => {
      // Invalidate list cache so new data appears
      invalidation.invalidatePagination({
        resource: "role",
        selectMethod: "getListPagination"
      });
    }
  }
});
```

---

### After Update

```typescript
const invalidation = useInvalidation();

const { mutate } = useUpdate({
  resource: "role",
  selectMethod: "update",
  mutationOptions: {
    onSuccess: (_, variables) => {
      const roleId = variables.params.pathParam.id;

      // Invalidate detail cache
      invalidation.invalidateOne({
        resource: "role",
        selectMethod: "getSingle",
        params: { pathParam: { id: roleId } }
      });

      // Invalidate list cache
      invalidation.invalidatePagination({
        resource: "role",
        selectMethod: "getListPagination"
      });
    }
  }
});
```

---

### After Delete

```typescript
const invalidation = useInvalidation();

const { mutate } = useDelete({
  resource: "role",
  selectMethod: "delete",
  mutationOptions: {
    onSuccess: (_, variables) => {
      // Reset detail from cache (no need to refetch)
      invalidation.resetOne({
        resource: "role",
        selectMethod: "getSingle",
        params: { pathParam: { id: variables.params.pathParam.id } }
      });

      // Invalidate list to refresh
      invalidation.invalidatePagination({
        resource: "role",
        selectMethod: "getListPagination"
      });
    }
  }
});
```

---

### Prefetch on Hover

```tsx
function RoleListItem({ role }: { role: RoleItem }) {
  const invalidation = useInvalidation();

  const handleMouseEnter = () => {
    // Prefetch detail on hover
    invalidation.prefetchOne({
      resource: "role",
      selectMethod: "getSingle",
      params: { pathParam: { id: role.id } },
      staleTime: 5 * 60 * 1000 // Fresh for 5 minutes
    });
  };

  return (
    <Link to={`/roles/${role.id}`} onMouseEnter={handleMouseEnter}>
      {role.name}
    </Link>
  );
}
```

---

### Logout - Clear All

```typescript
function useLogout() {
  const invalidation = useInvalidation();
  const queryClient = useQueryClient();

  return () => {
    // Clear auth token
    localStorage.removeItem("token");

    // Option 1: Invalidate specific resources
    invalidation.invalidateResource("user");
    invalidation.invalidateResource("role");
    invalidation.invalidateResource("profile");

    // Option 2: Clear everything
    queryClient.clear();

    // Redirect to login
    router.push("/login");
  };
}
```

---

## Query Key Patterns

The library uses the following query key patterns:

| Query Type      | Key Pattern                                 |
| --------------- | ------------------------------------------- |
| Single (useOne) | `[resource, method, params?]`               |
| Pagination      | `[resource, "pagination", method, params?]` |
| Infinite        | `[resource, "infinite", method, params?]`   |

**Examples:**

```typescript
// Single query
["role", "getSingle", { pathParam: { id: "123" } }]

// Pagination query
["role", "pagination", "getListPagination", { body: {...} }]

// Infinite query
["notification", "infinite", "getListPagination", { body: {...} }]
```

---

## Tips & Best Practices

### 1. Invalidate vs Reset

- **Invalidate**: Marks cache as stale. Will refetch if there is an observer.
- **Reset**: Removes from cache. Data is lost, query needs to fetch again.

Use invalidate for data that might still be needed. Use reset for data that is no longer relevant (e.g., deleted items).

### 2. Granular Invalidation

Prefer specific invalidation over broad invalidation:

```typescript
// ✅ Good - specific
invalidation.invalidateOne({
  resource: "role",
  selectMethod: "getSingle",
  params: { pathParam: { id: roleId } }
});

// ⚠️ Less optimal - too broad if not necessary
invalidation.invalidateResource("role");
```

### 3. Batch Related Invalidations

For operations that affect multiple queries, batch invalidations in onSuccess:

```typescript
onSuccess: () => {
  // All invalidations will be batched automatically by React Query
  invalidation.invalidateOne({ resource: "user", selectMethod: "getSingle", params });
  invalidation.invalidatePagination({ resource: "user", selectMethod: "getListPagination" });
  invalidation.invalidatePagination({ resource: "role", selectMethod: "getListPagination" });
};
```
