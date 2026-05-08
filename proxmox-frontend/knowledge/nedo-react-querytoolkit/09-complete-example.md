# Complete Integration Example

A comprehensive example of setting up and using `@sindika/query-toolkit` from scratch to component implementation.

## 1. Project Structure Setup

```
src/
├── api/
│   └── axios.ts                 # Axios instance
├── repository/
│   ├── index.ts                 # Register all repositories
│   ├── auth/
│   │   └── authRepository.ts
│   ├── role/
│   │   └── roleRepository.ts
│   └── user/
│       └── userRepository.ts
├── hooks/
│   └── queries.ts               # Hook factories
├── types/
│   ├── role/
│   │   ├── RoleResponse.ts
│   │   ├── RoleCreateRequest.ts
│   │   └── RoleUpdateRequest.ts
│   └── user/
│       └── ...
└── pages/
    └── roles/
        ├── RoleListPage.tsx
        ├── RoleDetailPage.tsx
        └── RoleFormModal.tsx
```

---

## 2. Axios Instance

```typescript
// src/api/axios.ts
import axios from "axios";

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  headers: {
    "Content-Type": "application/json"
  }
});

// Interceptor for auth token
apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem("token");
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Interceptor for error handling
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem("token");
      window.location.href = "/login";
    }
    // Return error response to be handled by mutation
    return Promise.reject(error.response?.data);
  }
);
```

---

## 3. Type Definitions

```typescript
// src/types/role/RoleResponse.ts
export interface RoleResponse {
  id: string;
  name: string;
  code: string;
  description: string;
  permissions: string[];
  createdAt: string;
  updatedAt: string;
}

// src/types/role/RoleCreateRequest.ts
export interface RoleCreateRequest {
  name: string;
  code: string;
  description?: string;
  permissions?: string[];
}

// src/types/role/RoleUpdateRequest.ts
export interface RoleUpdateRequest {
  name?: string;
  description?: string;
  permissions?: string[];
}

// src/types/role/RolePaginatedItem.ts
export interface RolePaginatedItem {
  id: string;
  name: string;
  code: string;
  createdAt: string;
}
```

---

## 4. Repository Definitions

### Role Repository

```typescript
// src/repository/role/roleRepository.ts
import type { CrudTypes } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import { apiClient } from "@/api/axios";
import type { RoleResponse } from "@/types/role/RoleResponse";
import type { RoleCreateRequest } from "@/types/role/RoleCreateRequest";
import type { RoleUpdateRequest } from "@/types/role/RoleUpdateRequest";
import type { RolePaginatedItem } from "@/types/role/RolePaginatedItem";

type RoleRepositoryTypes = CrudTypes<
  RoleCreateRequest,
  RoleUpdateRequest,
  RoleResponse,
  RolePaginatedItem
>;

export const roleRepository = createRepository<RoleRepositoryTypes>()({
  collection: "role",
  http: apiClient
});
```

### Auth Repository (Custom Methods Only)

```typescript
// src/repository/auth/authRepository.ts
import type { AxiosRequestConfig } from "axios";
import type { RequestParam, BaseResponse } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import { apiClient } from "@/api/axios";

interface LoginRequest {
  email: string;
  password: string;
}

interface LoginResponse {
  token: string;
  refreshToken: string;
}

interface UserInfoResponse {
  id: string;
  email: string;
  name: string;
  roles: string[];
}

export const authRepository = createRepository()({
  only: [],
  collection: "auth",
  http: apiClient,
  extraMethods: ({ http, collection }) => ({
    login: ({ body }: RequestParam<LoginRequest>, option?: AxiosRequestConfig) =>
      http
        .post<BaseResponse<LoginResponse>>(
          `${collection}/token`,
          { data: body },
          {
            signal: option?.signal
          }
        )
        .then((e) => e.data),

    userInfo: (_: undefined, option?: AxiosRequestConfig) =>
      http
        .get<BaseResponse<UserInfoResponse>>(`${collection}/userinfo`, {
          signal: option?.signal
        })
        .then((e) => e.data),

    logout: (_: undefined, option?: AxiosRequestConfig) =>
      http
        .post<BaseResponse>(
          `${collection}/logout`,
          {},
          {
            signal: option?.signal
          }
        )
        .then((e) => e.data)
  })
});
```

### Register Repositories

```typescript
// src/repository/index.ts
import { authRepository } from "./auth/authRepository";
import { roleRepository } from "./role/roleRepository";
import { userRepository } from "./user/userRepository";

export const repositories = {
  auth: authRepository,
  role: roleRepository,
  user: userRepository
} as const;

export type AppRepositories = typeof repositories;
```

---

## 5. Hook Factories

```typescript
// src/hooks/queries.ts
import {
  createUseOne,
  createQueryOption,
  createInvalidation,
  createUsePaginationUrl,
  createUsePaginationInternal,
  createUseMutationCreateUpdate,
  createPaginationQueryOption
} from "@sindika/query-toolkit";
import { repositories } from "@/repository";

// Single resource query
export const useOne = createUseOne(repositories);

// Pagination hooks
export const usePaginationUrl = createUsePaginationUrl(repositories);
export const usePaginationInternal = createUsePaginationInternal(repositories);

// Mutation hooks
export const { useCreate, useUpdate, useDelete } = createUseMutationCreateUpdate(repositories);

// Cache invalidation
export const useInvalidation = createInvalidation(repositories);

// Query options (for advanced use)
export const appQueryOptions = createQueryOption(repositories);
export const paginationQueryOptions = createPaginationQueryOption(repositories);
```

---

## 6. Component Implementations

### Role List Page

```tsx
// src/pages/roles/RoleListPage.tsx
import { useState } from "react";
import { usePaginationUrl, useDelete, useInvalidation } from "@/hooks/queries";
import { DataTable } from "@/components/ui/data-table";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { RoleFormModal } from "./RoleFormModal";
import { columns } from "./columns";

export function RoleListPage() {
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [editingRole, setEditingRole] = useState<string | null>(null);
  const invalidation = useInvalidation();

  // Pagination with URL state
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

  // Delete mutation
  const { mutate: deleteRole, isPending: isDeleting } = useDelete({
    resource: "role",
    selectMethod: "delete",
    mutationOptions: {
      onSuccess: () => {
        toast.success("Role deleted successfully");
        invalidation.invalidatePagination({
          resource: "role",
          selectMethod: "getListPagination"
        });
      },
      onError: (error) => {
        toast.error(error.message || "Failed to delete role");
      }
    }
  });

  const handleDelete = (id: string) => {
    if (confirm("Are you sure you want to delete this role?")) {
      deleteRole({ params: { pathParam: { id } } });
    }
  };

  const handleFormSuccess = () => {
    setIsCreateOpen(false);
    setEditingRole(null);
    invalidation.invalidatePagination({
      resource: "role",
      selectMethod: "getListPagination"
    });
  };

  return (
    <div className="container py-6">
      <div className="flex justify-between items-center mb-6">
        <h1 className="text-2xl font-bold">Roles</h1>
        <Button onClick={() => setIsCreateOpen(true)}>Create Role</Button>
      </div>

      <div className="mb-4">
        <Input
          placeholder="Search roles..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="max-w-sm"
        />
      </div>

      <DataTable
        columns={columns({ onEdit: setEditingRole, onDelete: handleDelete })}
        data={items}
        rowCount={rowCount}
        state={{ sorting, pagination }}
        onSortingChange={onSortingChange}
        onPaginationChange={onPaginationChange}
        manualSorting
        manualPagination
        loading={isFetching}
      />

      {/* Create Modal */}
      <RoleFormModal
        open={isCreateOpen}
        onClose={() => setIsCreateOpen(false)}
        onSuccess={handleFormSuccess}
      />

      {/* Edit Modal */}
      <RoleFormModal
        open={!!editingRole}
        roleId={editingRole}
        onClose={() => setEditingRole(null)}
        onSuccess={handleFormSuccess}
      />
    </div>
  );
}
```

### Role Detail Page

```tsx
// src/pages/roles/RoleDetailPage.tsx
import { useParams, useNavigate } from "react-router-dom";
import { useOne, useDelete, useInvalidation } from "@/hooks/queries";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

export function RoleDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const invalidation = useInvalidation();

  // Fetch role detail
  const {
    data: response,
    isPending,
    isError
  } = useOne({
    resource: "role",
    selectMethod: "getSingle",
    params: { pathParam: { id: id! } },
    queryOptions: {
      enabled: !!id
    }
  });

  const role = response?.data;

  // Delete mutation
  const { mutate: deleteRole, isPending: isDeleting } = useDelete({
    resource: "role",
    selectMethod: "delete",
    mutationOptions: {
      onSuccess: () => {
        toast.success("Role deleted successfully");
        invalidation.resetOne({
          resource: "role",
          selectMethod: "getSingle",
          params: { pathParam: { id: id! } }
        });
        navigate("/roles");
      }
    }
  });

  if (isPending) {
    return (
      <div className="container py-6">
        <Skeleton className="h-8 w-48 mb-4" />
        <Skeleton className="h-64 w-full" />
      </div>
    );
  }

  if (isError || !role) {
    return (
      <div className="container py-6">
        <p className="text-destructive">Role not found</p>
        <Button variant="link" onClick={() => navigate("/roles")}>
          Back to list
        </Button>
      </div>
    );
  }

  return (
    <div className="container py-6">
      <div className="flex justify-between items-center mb-6">
        <h1 className="text-2xl font-bold">{role.name}</h1>
        <div className="space-x-2">
          <Button variant="outline" onClick={() => navigate(`/roles/${id}/edit`)}>
            Edit
          </Button>
          <Button
            variant="destructive"
            onClick={() => deleteRole({ params: { pathParam: { id: id! } } })}
            disabled={isDeleting}
          >
            {isDeleting ? "Deleting..." : "Delete"}
          </Button>
        </div>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Role Details</CardTitle>
        </CardHeader>
        <CardContent>
          <dl className="grid grid-cols-2 gap-4">
            <div>
              <dt className="text-sm text-muted-foreground">Code</dt>
              <dd className="font-medium">{role.code}</dd>
            </div>
            <div>
              <dt className="text-sm text-muted-foreground">Description</dt>
              <dd>{role.description || "-"}</dd>
            </div>
            <div className="col-span-2">
              <dt className="text-sm text-muted-foreground">Permissions</dt>
              <dd className="flex flex-wrap gap-2 mt-1">
                {role.permissions.map((perm) => (
                  <span key={perm} className="px-2 py-1 bg-secondary rounded text-sm">
                    {perm}
                  </span>
                ))}
              </dd>
            </div>
          </dl>
        </CardContent>
      </Card>
    </div>
  );
}
```

### Role Form Modal

```tsx
// src/pages/roles/RoleFormModal.tsx
import { useEffect } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useOne, useCreate, useUpdate, useInvalidation } from "@/hooks/queries";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import {
  Form,
  FormField,
  FormItem,
  FormLabel,
  FormControl,
  FormMessage
} from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import type { BaseResponse } from "@sindika/query-toolkit";

const formSchema = z.object({
  name: z.string().min(1, "Name is required"),
  code: z.string().min(1, "Code is required"),
  description: z.string().optional()
});

type FormValues = z.infer<typeof formSchema>;

interface RoleFormModalProps {
  open: boolean;
  roleId?: string | null;
  onClose: () => void;
  onSuccess: () => void;
}

export function RoleFormModal({ open, roleId, onClose, onSuccess }: RoleFormModalProps) {
  const isEdit = !!roleId;
  const invalidation = useInvalidation();

  const form = useForm<FormValues>({
    resolver: zodResolver(formSchema),
    defaultValues: {
      name: "",
      code: "",
      description: ""
    }
  });

  // Fetch existing data for edit
  const { data: roleData } = useOne({
    resource: "role",
    selectMethod: "getSingle",
    params: { pathParam: { id: roleId! } },
    queryOptions: {
      enabled: isEdit && open
    }
  });

  // Populate form with existing data
  useEffect(() => {
    if (roleData?.data) {
      form.reset({
        name: roleData.data.name,
        code: roleData.data.code,
        description: roleData.data.description
      });
    }
  }, [roleData, form]);

  // Reset form when modal closes
  useEffect(() => {
    if (!open) {
      form.reset();
    }
  }, [open, form]);

  // Helper function to handle server errors
  const handleServerError = (error: BaseResponse<unknown>) => {
    toast.error(error.message || "An error occurred");

    const fieldErrors = error.error[0]?.errorDetails?.fieldErrors;
    if (fieldErrors) {
      Object.entries(fieldErrors).forEach(([field, errors]) => {
        if (errors.length > 0) {
          form.setError(field as keyof FormValues, {
            type: "server",
            message: errors[0].message
          });
        }
      });
    }
  };

  // Create mutation
  const { mutate: createRole, isPending: isCreating } = useCreate({
    resource: "role",
    selectMethod: "create",
    mutationOptions: {
      onSuccess: (response) => {
        toast.success(response.message || "Role created successfully");
        onSuccess();
      },
      onError: handleServerError
    }
  });

  // Update mutation
  const { mutate: updateRole, isPending: isUpdating } = useUpdate({
    resource: "role",
    selectMethod: "update",
    mutationOptions: {
      onSuccess: (response) => {
        toast.success(response.message || "Role updated successfully");

        // Invalidate detail cache
        invalidation.invalidateOne({
          resource: "role",
          selectMethod: "getSingle",
          params: { pathParam: { id: roleId! } }
        });

        onSuccess();
      },
      onError: handleServerError
    }
  });

  const isPending = isCreating || isUpdating;

  const handleSubmit = (values: FormValues) => {
    if (isEdit) {
      updateRole({
        params: {
          pathParam: { id: roleId! },
          body: values
        }
      });
    } else {
      createRole({
        params: { body: values }
      });
    }
  };

  return (
    <Dialog open={open} onOpenChange={(v) => !v && onClose()}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>{isEdit ? "Edit Role" : "Create Role"}</DialogTitle>
        </DialogHeader>

        <Form {...form}>
          <form onSubmit={form.handleSubmit(handleSubmit)} className="space-y-4">
            <FormField
              control={form.control}
              name="name"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Name</FormLabel>
                  <FormControl>
                    <Input {...field} placeholder="Admin" />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            <FormField
              control={form.control}
              name="code"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Code</FormLabel>
                  <FormControl>
                    <Input {...field} placeholder="ADMIN" disabled={isEdit} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            <FormField
              control={form.control}
              name="description"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Description</FormLabel>
                  <FormControl>
                    <Textarea {...field} placeholder="Role description..." />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            <div className="flex justify-end gap-2 pt-4">
              <Button type="button" variant="outline" onClick={onClose}>
                Cancel
              </Button>
              <Button type="submit" disabled={isPending}>
                {isPending ? "Saving..." : isEdit ? "Update" : "Create"}
              </Button>
            </div>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}
```

---

## 7. Best Practices

### Type Safety

Always define clear types for your repository:

```typescript
// ✅ Good
type UserRepository = CrudTypes<CreateReq, UpdateReq, Response, PaginatedItem>;
const repo = createRepository<UserRepository>()({ ... });

// ❌ Bad - loses type safety
const repo = createRepository()({ ... });
```

### Cache Invalidation Pattern

Always invalidate related caches after mutations:

```typescript
onSuccess: () => {
  // Invalidate list
  invalidation.invalidatePagination({
    resource: "role",
    selectMethod: "getListPagination"
  });

  // Invalidate detail if updated
  if (roleId) {
    invalidation.invalidateOne({
      resource: "role",
      selectMethod: "getSingle",
      params: { pathParam: { id: roleId } }
    });
  }
};
```

### Error Handling Pattern

Create reusable helpers for server errors:

```typescript
// src/utils/formErrors.ts
export function setServerErrors<T extends FieldValues>(
  form: UseFormReturn<T>,
  error: BaseResponse<unknown>
) {
  const fieldErrors = error.error[0]?.errorDetails?.fieldErrors;
  if (fieldErrors) {
    Object.entries(fieldErrors).forEach(([field, errors]) => {
      if (errors.length > 0) {
        form.setError(field as Path<T>, {
          type: "server",
          message: errors[0].message
        });
      }
    });
  }
}
```

### Loading States

Use loading states for a better UX:

```tsx
<Button disabled={isPending}>
  {isPending ? (
    <>
      <Loader2 className="mr-2 h-4 w-4 animate-spin" />
      Saving...
    </>
  ) : (
    "Save"
  )}
</Button>
```
