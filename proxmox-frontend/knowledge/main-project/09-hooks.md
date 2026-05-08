# Custom Hooks

This document covers custom React hooks used throughout the application.

## Query Toolkit Hooks

### useQueryToolkit.ts

Factory file that creates typed hooks from repositories:

```typescript
// src/hooks/useQueryToolkit.ts
import { repositories } from "@/repository/repositories";
import {
  createInfiniteQueryOptions,
  createInvalidation,
  createPaginationQueryOption,
  createQueryOption,
  createUseInfinitePagination,
  createUseMutationCreateUpdate,
  createUseOne,
  createUsePaginationInternal,
  createUsePaginationUrl
} from "@sindika/query-toolkit";
import type { UseQueryOptions } from "@tanstack/react-query";

// Pagination with URL state (using nuqs)
export const usePaginationUrl = createUsePaginationUrl(repositories);

// Pagination with internal state
export const usePaginationInternal = createUsePaginationInternal(repositories);

// Fetch single resource
export const useOne = createUseOne(repositories);

// Mutations
export const { useCreate, useDelete, useUpdate } = createUseMutationCreateUpdate(repositories);

// Cache invalidation
export const useInvalidation = createInvalidation(repositories);

// Query options for useQuery
export const appQueryOptions = createQueryOption(repositories);
export const appPaginationQueryOptions = createPaginationQueryOption(repositories);
export const appInfiniteQueryOptions = createInfiniteQueryOptions(repositories);

// Infinite scroll pagination
export const useInfinitePagination = createUseInfinitePagination(repositories);

// Type helper
export type ExtractBaseResponse<T> =
  T extends UseQueryOptions<infer TData, any, any, any> ? TData : never;
```

## Data Fetching Hooks

### useOne

Fetch a single resource:

```typescript
import { useOne } from "@/hooks/useQueryToolkit";

const { data, isLoading, error } = useOne({
  resource: "user",
  selectMethod: "getOne",
  getParams: () => ({ pathParam: { id: userId } }),
  queryOptions: {
    enabled: !!userId,
    staleTime: 1000 * 60 * 5 // 5 minutes
  }
});

// For extra methods
const { data: roleData } = useOne({
  resource: "user",
  selectMethod: "getRoleProfile", // Extra method
  getParams: () => ({ pathParam: { id: userId } })
});

// Access data
const user = data?.data;
```

### usePaginationUrl

Pagination with URL query string state:

```typescript
import { usePaginationUrl } from "@/hooks/useQueryToolkit";

const {
  search, // Current search value
  refetch, // Refetch function
  rowCount, // Total rows
  setSearch, // Update search
  isFetching, // Loading state
  items: data, // Current page data
  tableState: { sorting, pagination },
  tableCallbacks: { onSortingChange, onPaginationChange }
} = usePaginationUrl({
  resource: "role",
  selectMethod: "getListPagination",
  getParams: (state) => ({ body: state }) // Pass pagination state to API
});
```

### usePaginationInternal

Pagination with internal React state:

```typescript
import { usePaginationInternal } from "@/hooks/useQueryToolkit";

const { search, setSearch, items, rowCount, isFetching, tableState, tableCallbacks } =
  usePaginationInternal({
    resource: "user",
    selectMethod: "getUserPageAccessListPagination",
    getParams: (state) => ({
      body: state,
      pathParam: { id: userId }
    })
  });
```

### useInfinitePagination

For infinite scroll:

```typescript
import { useInfinitePagination } from "@/hooks/useQueryToolkit";

const { items, hasNextPage, fetchNextPage, isFetchingNextPage, search, setSearch } =
  useInfinitePagination({
    resource: "notification",
    selectMethod: "getListPagination",
    getParams: (state) => ({ body: state })
  });
```

## Mutation Hooks

### useCreate

```typescript
import { useCreate, useInvalidation } from "@/hooks/useQueryToolkit";
import { toast } from "sonner";

const invalidation = useInvalidation();

const { mutate, isPending } = useCreate({
  resource: "role",
  selectMethod: "create",
  mutationOptions: {
    onError: (error) => {
      toast.error(error.message);
      form.setServerError(error.error);
    },
    onSuccess: (data) => {
      toast.success(data.message ?? "Created successfully");
      invalidation.invalidatePagination({
        resource: "role",
        selectMethod: "getListPagination"
      });
      closeModal();
    }
  }
});

// Call mutation
mutate({ body: formValues });
```

### useUpdate

```typescript
import { useUpdate, useInvalidation } from "@/hooks/useQueryToolkit";

const invalidation = useInvalidation();

const { mutate, isPending } = useUpdate({
  resource: "user",
  selectMethod: "update",
  mutationOptions: {
    onSuccess: (data) => {
      toast.success(data.message);
      invalidation.invalidateOne({
        resource: "user",
        selectMethod: "getOne",
        params: { pathParam: { id: userId } }
      });
    }
  }
});

mutate({ body: formValues, pathParam: { id: userId } });
```

### useDelete

```typescript
import { useDelete, useInvalidation } from "@/hooks/useQueryToolkit";

const invalidation = useInvalidation();

const { mutate, isPending } = useDelete({
  resource: "role",
  selectMethod: "delete",
  mutationOptions: {
    onSuccess: () => {
      toast.success("Deleted successfully");
      invalidation.invalidatePagination({
        resource: "role",
        selectMethod: "getListPagination"
      });
    }
  }
});

mutate({ pathParam: { id: roleId } });
```

## Cache Invalidation

### useInvalidation

```typescript
import { useInvalidation } from "@/hooks/useQueryToolkit";

const invalidation = useInvalidation();

// Invalidate paginated list
invalidation.invalidatePagination({
  resource: "user",
  selectMethod: "getListPagination"
});

// Invalidate single query
invalidation.invalidateOne({
  resource: "user",
  selectMethod: "getOne",
  params: { pathParam: { id: userId } }
});
```

## Form Hooks

### useSindikaForm

Form handling with schema validation:

```typescript
// src/hooks/useSindikaForm.ts
import type { SindikaSchema } from "@sindika/validation";
import { useState } from "react";
import { sindikaSchemaResolver } from "@sindika/validation/react-hook-form";
import { useForm, type FieldPath, type FieldValues, type UseFormProps } from "react-hook-form";

export function useSindikaForm<
  TFieldValues extends FieldValues,
  TDetail = unknown,
  TMetadata = unknown
>({
  schema,
  ...options
}: {
  schema: SindikaSchema<TFieldValues, TMetadata>;
} & Omit<UseFormProps<TFieldValues>, "resolver">) {
  const [detail, setDetail] = useState<TDetail>();
  const [serverError, setServerError] = useState<ApiError[]>([]);

  const form = useForm<TFieldValues>({
    ...options,
    criteriaMode: "all",
    resolver: sindikaSchemaResolver(schema)
  });

  const registerWithSchema = <TFieldName extends FieldPath<TFieldValues>>(name: TFieldName) => {
    return {
      name,
      schema,
      serverError,
      control: form.control
    };
  };

  return {
    ...form,
    schema,
    serverError,
    setServerError,
    setDetail,
    detail,
    registerWithSchema
  };
}
```

### Usage

```typescript
import { useSindikaForm } from "@/hooks/useSindikaForm";
import { createUserSchema } from "../core/schema/CreateUserSchema";

const form = useSindikaForm<UserCreateRequest>({
  schema: createUserSchema,
  defaultValues: {
    name: "",
    email: "",
    isSuper: false
  }
});

// In component
<RHFInputField {...form.registerWithSchema("name")} />
<RHFInputField {...form.registerWithSchema("email")} />
```

### useInputFieldUtils

Utilities for form fields:

```typescript
import { useInputFieldUtils } from "@/hooks/useSindikaForm";

const {
  metadata, // Field metadata from schema
  defaultPlaceholder, // Generated placeholder
  localizedFieldName, // Translated label
  registerInputField, // Props for InputFieldLabel
  transformRHFFieldError // Transform errors for display
} = useInputFieldUtils({
  path: "name",
  schema: createUserSchema,
  defaultPlaceholderType: "input" // or "select"
});
```

## Utility Hooks

### useBreadcrumbData

Set dynamic breadcrumb labels:

```typescript
import { useBreadcrumbData } from "@/hooks/useBreadcrumbContext";

const UserDetailPage = () => {
  const { data, isLoading } = useOne({ ... });

  // Updates breadcrumb for current route
  useBreadcrumbData(data?.data?.name ?? "Loading...", isLoading);

  return <div>...</div>;
};
```

### useMobile

Detect mobile viewport:

```typescript
import { useMobile } from "@/hooks/useMobile";

const isMobile = useMobile();

return isMobile ? <MobileLayout /> : <DesktopLayout />;
```

### useFilterSelect

Filter and search for select components:

```typescript
import { useFilterSelect } from "@/hooks/useFilterSelect";

const { search, setSearch, filteredOptions } = useFilterSelect({
  options: allOptions,
  filterKey: "label"
});
```

### usePaginationComboboxOptions

For paginated combobox/select:

```typescript
import { usePaginationComboboxOptions } from "@/hooks/usePaginationComboboxOptions";

const { options, isLoading, search, setSearch, hasMore, loadMore } = usePaginationComboboxOptions({
  resource: "user",
  selectMethod: "getListPagination",
  labelKey: "name",
  valueKey: "id"
});
```

## Query Options

For advanced use with `useQuery`:

```typescript
import { appQueryOptions, appPaginationQueryOptions } from "@/hooks/useQueryToolkit";
import { useQuery } from "@tanstack/react-query";

// Single resource query options
const queryOptions = appQueryOptions.one({
  resource: "user",
  selectMethod: "getOne",
  getParams: () => ({ pathParam: { id } })
});

const { data } = useQuery(queryOptions);

// Pagination query options
const paginationOptions = appPaginationQueryOptions.pagination({
  resource: "role",
  selectMethod: "getListPagination",
  getParams: (state) => ({ body: state })
});
```

## Page Access Check

Role-based access control for UI elements using page permissions.

### usePageAccessCheck Hook

Check if user has access to specific page events:

```typescript
// src/hooks/usePageAccessCheck.tsx
import type { UppercaseRepositoryKeys } from "@/repository/repositories";
import { useOne } from "./useQueryToolkit";
import { useMemo } from "react";

const availableDefaultEvents = ["update", "delete", "view", "menu", "insert"] as const;

export type AvailableDefaultEvent = (typeof availableDefaultEvents)[number];

export interface UsePageAccessCheckProps {
  event: (AvailableDefaultEvent | (string & {}))[];
  page: UppercaseRepositoryKeys | (string & {});
  operator?: "and" | "or";
}

export const usePageAccessCheck = ({ event, page, operator = "or" }: UsePageAccessCheckProps) => {
  const { data } = useOne({
    resource: "auth",
    selectMethod: "pageAccess",
    queryOptions: { enabled: false }
  });

  const haveAccess = useMemo(() => {
    if (operator === "and") {
      return event.every((e) => data?.data?.[page]?.includes(e)) ?? false;
    } else if (operator === "or") {
      return event.some((e) => data?.data?.[page]?.includes(e)) ?? false;
    }
    return;
  }, [data?.data, event, operator, page]);

  return haveAccess;
};
```

### Hook Usage

```typescript
import { usePageAccessCheck } from "@/hooks/usePageAccessCheck";

// Single event check
const canEdit = usePageAccessCheck({
  page: "MATERIAL",
  event: ["update"]
});

// Multiple events with OR (any match)
const canManage = usePageAccessCheck({
  page: "MATERIAL",
  event: ["insert", "update", "delete"],
  operator: "or"
});

// Multiple events with AND (all must match)
const hasFullAccess = usePageAccessCheck({
  page: "MATERIAL",
  event: ["insert", "update", "delete"],
  operator: "and"
});

// Conditional rendering
if (canEdit) {
  return <EditButton />;
}
```

### PageAccessCheck Component

Declarative component for single event access check:

```typescript
// src/components/access/PageAccessCheck.tsx
import { usePageAccessCheck, type AvailableDefaultEvent } from "@/hooks/usePageAccessCheck";

interface PageAccessCheckProps {
  event: AvailableDefaultEvent | (string & {});
  page: string;
  children: React.ReactNode;
  fallback?: React.ReactNode;
}

export default function PageAccessCheck({
  event,
  page,
  children,
  fallback = null
}: PageAccessCheckProps) {
  const haveAccess = usePageAccessCheck({ event: [event], page });

  if (!haveAccess) {
    return <>{fallback}</>;
  }

  return children;
}
```

### PageAccessCheckMulti Component

For checking multiple events with operator:

```typescript
// src/components/access/PageAccessCheckMulti.tsx
import { usePageAccessCheck, type UsePageAccessCheckProps } from "@/hooks/usePageAccessCheck";

interface PageAccessCheckMultiProps extends UsePageAccessCheckProps {
  children: React.ReactNode;
  fallback?: React.ReactNode;
}

export function PageAccessCheckMulti({
  children,
  fallback = null,
  ...props
}: PageAccessCheckMultiProps) {
  const haveAccess = usePageAccessCheck(props);

  if (!haveAccess) {
    return <>{fallback}</>;
  }

  return children;
}
```

### Component Usage

```typescript
import PageAccessCheck from "@/components/access/PageAccessCheck";
import { PageAccessCheckMulti } from "@/components/access/PageAccessCheckMulti";

// Single event - show create button only if user has insert permission
<PageAccessCheck page="MATERIAL" event="insert">
  <CreateMaterialButton />
</PageAccessCheck>

// Multiple events with OR - show upload button if user has either permission
<PageAccessCheckMulti
  page="MATERIAL"
  event={["downloadtemplate", "importexcel"]}
  operator="or"
>
  <MasterUploadFileButton />
</PageAccessCheckMulti>

// Multiple events with AND - show only if user has ALL permissions
<PageAccessCheckMulti
  page="MATERIAL"
  event={["insert", "update", "delete"]}
  operator="and"
>
  <AdminPanel />
</PageAccessCheckMulti>

// With fallback content
<PageAccessCheck
  page="MATERIAL"
  event="view"
  fallback={<NoAccessMessage />}
>
  <MaterialDetail />
</PageAccessCheck>
```

### Default Events

| Event    | Description             |
| -------- | ----------------------- |
| `view`   | View/read access        |
| `menu`   | Show in menu/navigation |
| `insert` | Create new records      |
| `update` | Edit existing records   |
| `delete` | Delete records          |

Custom events can also be used (e.g., `"downloadtemplate"`, `"importexcel"`).

### Complete Page Example

```typescript
// pages/MaterialListPage.tsx
import { PageAccessCheckMulti } from "@/components/access/PageAccessCheckMulti";
import PageAccessCheck from "@/components/access/PageAccessCheck";

const MaterialListPage = () => {
  const { formatMessage } = useIntl();
  const { rowCount } = usePaginationUrl({ ... });

  return (
    <Container>
      <CustomToolbar
        title={formatMessage({ id: "MENU.MASTER.MATERIAL" }) + ` (${rowCount})`}
        description={formatMessage({ id: "MASTER.MATERIAL.LIST.PAGE.DESCRIPTION" })}
        actions={
          <>
            <SyncMaterialButton />
            <PageAccessCheckMulti
              page="MATERIAL"
              event={["downloadtemplate", "importexcel"]}
              operator="or"
            >
              <MasterUploadFileButton />
            </PageAccessCheckMulti>
            <PageAccessCheck page="MATERIAL" event="insert">
              <CreateMaterialButton />
            </PageAccessCheck>
          </>
        }
      />
      <MaterialListDataGrid />
    </Container>
  );
};
```
