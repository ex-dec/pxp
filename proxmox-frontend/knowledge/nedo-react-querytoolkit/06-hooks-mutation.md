# Mutation Hooks

Documentation for hooks that handle Create, Update, and Delete operations.

## createUseMutationCreateUpdate

A factory function for creating mutation hooks.

### Setup

```typescript
import { createUseMutationCreateUpdate } from "@sindika/query-toolkit";
import { repositories } from "@/repository";

export const { useCreate, useDelete, useUpdate } = createUseMutationCreateUpdate(repositories);
```

---

## useCreate / useUpdate / useDelete

All three hooks share the same API, differing only semantically.

### Parameters

```typescript
useCreate({
  resource: string;
  selectMethod: string;
  mutationOptions?: UseMutationOptions;
})
```

| Parameter         | Type                 | Required | Description                      |
| ----------------- | -------------------- | -------- | -------------------------------- |
| `resource`        | `keyof Repositories` | ✅       | Key of the registered repository |
| `selectMethod`    | method key           | ✅       | Method name to call              |
| `mutationOptions` | `UseMutationOptions` | ❌       | TanStack Query mutation options  |

### Return Value

```typescript
{
  mutate: (params: RequestParam) => void;   // Fire and forget
  mutateAsync: (params: RequestParam) => Promise<BaseResponse>;  // Awaitable
  isPending: boolean;
  isSuccess: boolean;
  isError: boolean;
  error: BaseResponse | null;
  data: BaseResponse | undefined;
  reset: () => void;
}
```

---

## Usage Examples

### Create

```typescript
function CreateRoleForm() {
  const form = useForm<RoleCreateRequest>();

  const { mutate, isPending } = useCreate({
    resource: "role",
    selectMethod: "create",
    mutationOptions: {
      onSuccess: (response) => {
        toast.success(response.message ?? "Role created successfully");
        form.reset();
      },
      onError: (error) => {
        toast.error(error.message);
      }
    }
  });

  const handleSubmit = (data: RoleCreateRequest) => {
    mutate({
      params: { body: data }
    });
  };

  return (
    <Form onSubmit={handleSubmit}>
      <Input {...form.register("name")} />
      <Input {...form.register("description")} />
      <Button type="submit" disabled={isPending}>
        {isPending ? "Creating..." : "Create Role"}
      </Button>
    </Form>
  );
}
```

---

### Update

```typescript
function EditRoleForm({ roleId }: { roleId: string }) {
  const form = useForm<RoleUpdateRequest>();

  const { mutate, isPending } = useUpdate({
    resource: "role",
    selectMethod: "update",
    mutationOptions: {
      onSuccess: (response) => {
        toast.success(response.message ?? "Role updated successfully");
      },
      onError: (error) => {
        toast.error(error.message);
      }
    }
  });

  const handleSubmit = (data: RoleUpdateRequest) => {
    mutate({
      params: {
        pathParam: { id: roleId },
        body: data
      }
    });
  };

  return (
    <Form onSubmit={handleSubmit}>
      <Input {...form.register("name")} />
      <Input {...form.register("description")} />
      <Button type="submit" disabled={isPending}>
        {isPending ? "Updating..." : "Update Role"}
      </Button>
    </Form>
  );
}
```

---

### Delete

```typescript
function DeleteRoleButton({ roleId, onSuccess }: Props) {
  const { mutate, isPending } = useDelete({
    resource: "role",
    selectMethod: "delete",
    mutationOptions: {
      onSuccess: (response) => {
        toast.success(response.message ?? "Role deleted successfully");
        onSuccess?.();
      },
      onError: (error) => {
        toast.error(error.message);
      }
    }
  });

  const handleDelete = () => {
    if (confirm("Are you sure you want to delete this role?")) {
      mutate({
        params: { pathParam: { id: roleId } }
      });
    }
  };

  return (
    <Button variant="destructive" onClick={handleDelete} disabled={isPending}>
      {isPending ? "Deleting..." : "Delete"}
    </Button>
  );
}
```

---

## Error Handling

### Form Field Errors

Integration with form validation using field errors from response:

```typescript
const { mutate, isPending } = useCreate({
  resource: "user",
  selectMethod: "create",
  mutationOptions: {
    onError: (error) => {
      // error is BaseResponse

      // Handle form-level errors
      if (error.message) {
        toast.error(error.message);
      }

      // Handle field-level errors
      const errorDetails = error.error[0]?.errorDetails;
      if (errorDetails) {
        // Set form errors
        Object.entries(errorDetails.fieldErrors).forEach(([field, errors]) => {
          form.setError(field as keyof FormData, {
            message: errors[0]?.message
          });
        });

        // Handle form-level errors
        errorDetails.formErrors.forEach((err) => {
          toast.error(err.message);
        });
      }
    }
  }
});
```

### With React Hook Form

```typescript
import { useForm } from "react-hook-form";

function CreateUserForm() {
  const form = useForm<UserCreateRequest>();

  const { mutate, isPending } = useCreate({
    resource: "user",
    selectMethod: "create",
    mutationOptions: {
      onError: (error) => {
        // Using helper function
        setServerError(form, error);
      },
      onSuccess: (response) => {
        toast.success(response.message);
        form.reset();
      }
    }
  });

  // Helper function to set server errors
  function setServerError(form: UseFormReturn, error: BaseResponse) {
    const fieldErrors = error.error[0]?.errorDetails?.fieldErrors;

    if (fieldErrors) {
      Object.entries(fieldErrors).forEach(([field, errors]) => {
        if (errors.length > 0) {
          form.setError(field as any, {
            type: "server",
            message: errors[0].message
          });
        }
      });
    }
  }

  return (
    <Form onSubmit={form.handleSubmit((data) => mutate({ params: { body: data } }))}>
      <FormField
        control={form.control}
        name="email"
        render={({ field, fieldState }) => (
          <FormItem>
            <FormLabel>Email</FormLabel>
            <FormControl>
              <Input {...field} />
            </FormControl>
            {fieldState.error && <FormMessage>{fieldState.error.message}</FormMessage>}
          </FormItem>
        )}
      />
      <Button type="submit" disabled={isPending}>
        Submit
      </Button>
    </Form>
  );
}
```

---

## With Cache Invalidation

After a successful mutation, you typically need to invalidate related queries:

```typescript
import { useInvalidation } from "@/hooks/queries";

function CreateRoleForm() {
  const invalidation = useInvalidation();

  const { mutate, isPending } = useCreate({
    resource: "role",
    selectMethod: "create",
    mutationOptions: {
      onSuccess: (response) => {
        toast.success(response.message);

        // Invalidate pagination cache
        invalidation.invalidatePagination({
          resource: "role",
          selectMethod: "getListPagination"
        });

        closeModal();
      }
    }
  });

  // ...
}
```

---

## mutateAsync for Sequential Operations

`mutateAsync` returns a Promise that can be awaited:

```typescript
async function handleSubmit(data: FormData) {
  try {
    // Create user first
    const userResponse = await createUserMutation.mutateAsync({
      params: { body: { name: data.name, email: data.email } }
    });

    // Then assign role
    await assignRoleMutation.mutateAsync({
      params: {
        body: {
          userId: userResponse.data!.id,
          roleId: data.roleId
        }
      }
    });

    toast.success("User created and role assigned!");
  } catch (error) {
    // Error will be handled by onError if defined
  }
}
```

---

## Custom Method Mutations

Mutations are not limited to CRUD methods. They can be used for custom methods:

```typescript
// Repository with custom method
const authRepository = createRepository()({
  only: [],
  collection: "auth",
  http: axios,
  extraMethods: ({ http, collection }) => ({
    login: (
      { body }: RequestParam<{ email: string; password: string }>,
      option?: AxiosRequestConfig
    ) =>
      http.post<BaseResponse<{ token: string }>>(`${collection}/token`, body).then((e) => e.data),

    changePassword: (
      { body }: RequestParam<{ oldPassword: string; newPassword: string }>,
      option?: AxiosRequestConfig
    ) => http.post<BaseResponse>(`${collection}/change-password`, body).then((e) => e.data)
  })
});

// Using mutation for login
const { mutate: login, isPending } = useCreate({
  resource: "auth",
  selectMethod: "login",
  mutationOptions: {
    onSuccess: (response) => {
      localStorage.setItem("token", response.data!.token);
      router.push("/dashboard");
    }
  }
});

login({ params: { body: { email, password } } });
```

---

## Optimistic Updates

For a more responsive UX, you can use optimistic updates:

```typescript
const queryClient = useQueryClient();

const { mutate } = useUpdate({
  resource: "todo",
  selectMethod: "update",
  mutationOptions: {
    onMutate: async (variables) => {
      // Cancel outgoing refetches
      await queryClient.cancelQueries({ queryKey: ["todo", "getSingle"] });

      // Snapshot previous value
      const previousTodo = queryClient.getQueryData([
        "todo",
        "getSingle",
        variables.params.pathParam.id
      ]);

      // Optimistically update
      queryClient.setQueryData(["todo", "getSingle", variables.params.pathParam.id], (old) => ({
        ...old,
        data: { ...old.data, ...variables.params.body }
      }));

      return { previousTodo };
    },
    onError: (err, variables, context) => {
      // Rollback on error
      queryClient.setQueryData(
        ["todo", "getSingle", variables.params.pathParam.id],
        context?.previousTodo
      );
    },
    onSettled: () => {
      // Refetch after error or success
      queryClient.invalidateQueries({ queryKey: ["todo"] });
    }
  }
});
```
