# Best Practices

This document covers coding standards, conventions, and best practices for React TypeScript projects.

## Code Organization

### File Structure

- One component per file (with the exception of closely related components)
- File name matches the main export
- Keep files under 300 lines when possible
- Extract complex logic into hooks or utilities

### Folder Naming

| Type              | Convention | Example                |
| ----------------- | ---------- | ---------------------- |
| Module folders    | kebab-case | `role-administration/` |
| Component folders | kebab-case | `input-field/`         |
| Type folders      | kebab-case | `user/`                |

### File Naming

| Type       | Convention           | Example               |
| ---------- | -------------------- | --------------------- |
| Components | PascalCase           | `UserListPage.tsx`    |
| Hooks      | camelCase with `use` | `useSindikaForm.ts`   |
| Utilities  | camelCase            | `utils.ts`            |
| Types      | PascalCase           | `UserResponse.ts`     |
| Constants  | PascalCase           | `RouteConstants.ts`   |
| Schemas    | PascalCase + Schema  | `CreateUserSchema.ts` |

## Component Patterns

### Functional Components

```typescript
// Prefer function declarations for components
export default function UserListPage() {
  return <div>...</div>;
}

// Use arrow functions for inline components
const UserCard = ({ user }: { user: UserResponse }) => (
  <Card>{user.name}</Card>
);
```

### Props Interface

```typescript
// Define props interface before component
interface UserCardProps {
  user: UserResponse;
  onEdit: (id: string) => void;
  onDelete: (id: string) => void;
  isLoading?: boolean;
}

export function UserCard({ user, onEdit, onDelete, isLoading = false }: UserCardProps) {
  // ...
}
```

### Destructure Props

```typescript
// Good
function UserCard({ user, onEdit }: UserCardProps) {
  return <div>{user.name}</div>;
}

// Avoid
function UserCard(props: UserCardProps) {
  return <div>{props.user.name}</div>;
}
```

## Import Organization

### Order

1. React and external libraries
2. Internal absolute imports (@/)
3. Relative imports
4. Types (at the end with `type` keyword)

```typescript
// External
import { useState, useEffect } from "react";
import { useNavigate } from "react-router";
import { useIntl } from "react-intl";
import { toast } from "sonner";

// Internal absolute
import { useOne, useCreate } from "@/hooks/useQueryToolkit";
import { Button } from "@/components/ui/button";
import Container from "@/components/layout/Container";

// Relative
import UserDataGrid from "./partials/data-grid/UserDataGrid";
import { createUserSchema } from "./core/schema/CreateUserSchema";

// Types
import type { UserResponse } from "@/types/user/UserResponse";
import type { CreateUserSchemaType } from "./core/schema/CreateUserSchema";
```

### Type Imports

```typescript
// Always use 'type' for type-only imports
import type { UserResponse } from "@/types/user/UserResponse";
import type { ColumnDef } from "@tanstack/react-table";
```

## State Management

### Choose the Right Tool

| Scenario                        | Solution                             |
| ------------------------------- | ------------------------------------ |
| Server state                    | React Query via hooks                |
| URL state (pagination, filters) | nuqs with `usePaginationUrl`         |
| Global UI state                 | Zustand (`useAppStore`)              |
| Form state                      | react-hook-form via `useSindikaForm` |
| Local component state           | `useState`                           |
| Derived state                   | `useMemo`                            |

### Minimize State

```typescript
// Bad: Derived state as separate state
const [items, setItems] = useState<Item[]>([]);
const [filteredItems, setFilteredItems] = useState<Item[]>([]);

// Good: Derive from existing state
const [items, setItems] = useState<Item[]>([]);
const [filter, setFilter] = useState("");
const filteredItems = useMemo(
  () => items.filter((item) => item.name.includes(filter)),
  [items, filter]
);
```

## Form Handling

### Use Schema-Driven Forms

```typescript
// 1. Define schema with validation and metadata
const schema = createUserSchema(intl);

// 2. Create form with schema
const form = useSindikaForm<CreateUserSchemaType>({
  schema,
  defaultValues: { name: "", email: "" }
});

// 3. Use registerWithSchema for fields
<RHFInputField {...form.registerWithSchema("name")} />
```

### Handle Server Errors

```typescript
const { mutate } = useCreate({
  resource: "user",
  selectMethod: "create",
  mutationOptions: {
    onError: (error) => {
      toast.error(error.message);
      form.setServerError(error.error); // Set field-level errors
    }
  }
});
```

### Reset Form After Load

```typescript
const { data, isLoading } = useOne({ ... });

useEffect(() => {
  if (data?.data) {
    form.reset({
      id: data.data.id,
      name: data.data.name,
      email: data.data.email
    });
  }
}, [data]);
```

## API Patterns

### Use Repository Pattern

```typescript
// Don't call axios directly
// Bad
const response = await axios.get("/users");

// Good
const { data } = useOne({
  resource: "user",
  selectMethod: "getOne",
  getParams: () => ({ pathParam: { id } })
});
```

### Invalidate After Mutations

```typescript
const invalidation = useInvalidation();

const { mutate } = useCreate({
  resource: "user",
  selectMethod: "create",
  mutationOptions: {
    onSuccess: () => {
      invalidation.invalidatePagination({
        resource: "user",
        selectMethod: "getListPagination"
      });
    }
  }
});
```

## Error Handling

### Toast for User Feedback

```typescript
import { toast } from "sonner";

// Success
toast.success("User created successfully");

// Error
toast.error("Failed to create user");

// From API response
toast.success(response.message);
toast.error(error.message);
```

### Loading States

```typescript
// Button with loading
<Button disabled={isPending}>
  {isPending ? "Saving..." : "Save"}
</Button>

// Input with skeleton
<RHFInputField {...form.registerWithSchema("name")} isLoading={isLoading} />
```

## TypeScript Patterns

### Prefer Explicit Types

```typescript
// Good: Explicit function return type
function getUser(id: string): Promise<UserResponse> {
  return userRepository.getOne({ pathParam: { id } });
}

// Good: Explicit generic type
const [items, setItems] = useState<UserResponse[]>([]);
```

### Use Type Narrowing

```typescript
// Check before accessing
if (data?.data) {
  console.log(data.data.name);
}

// Use optional chaining
const name = user?.profile?.name ?? "Unknown";
```

### Avoid `any`

```typescript
// Bad
function process(data: any) { ... }

// Good
function process<T>(data: T) { ... }
function process(data: unknown) { ... }
function process(data: Record<string, unknown>) { ... }
```

## Performance

### Lazy Load Routes

```typescript
const UserListPage = lazy(() => import("./pages/UserListPage"));
```

### Memoize Expensive Computations

```typescript
const sortedItems = useMemo(() => items.sort((a, b) => a.name.localeCompare(b.name)), [items]);
```

### Use Granular Selectors

```typescript
// Bad: Re-renders on any store change
const store = useAppStore();

// Good: Re-renders only when modal changes
const openModal = useAppStore((s) => s.openModal);
const modal = useAppStoreSelector.use.modal();
```

## Naming Conventions

### Variables and Functions

| Type             | Convention                   | Example                       |
| ---------------- | ---------------------------- | ----------------------------- |
| Boolean          | `is`, `has`, `should` prefix | `isLoading`, `hasError`       |
| Event handlers   | `handle` prefix              | `handleSubmit`, `handleClick` |
| Render functions | `render` prefix              | `renderItem`, `renderHeader`  |
| Data fetching    | Descriptive action           | `fetchUsers`, `loadData`      |

### Components

| Type   | Convention               | Example            |
| ------ | ------------------------ | ------------------ |
| Page   | `{Entity}{Action}Page`   | `UserListPage`     |
| Modal  | `{Action}{Entity}Modal`  | `CreateUserModal`  |
| Button | `{Action}{Entity}Button` | `CreateUserButton` |
| Grid   | `{Entity}DataGrid`       | `UserDataGrid`     |
| Column | `{Entity}ActionColumn`   | `UserActionColumn` |

## Code Quality

### Early Returns

```typescript
// Good: Return early for edge cases
function processUser(user: UserResponse | null) {
  if (!user) return null;
  if (!user.isActive) return <InactiveUser />;
  return <ActiveUser user={user} />;
}
```

### Destructure in Function Args

```typescript
// Good
function UserCard({ name, email, onEdit }: UserCardProps) {
  return <div onClick={() => onEdit()}>{name}</div>;
}
```

### Use Template Literals

```typescript
// Good
const url = `${baseUrl}/users/${userId}`;
const message = `Hello, ${user.name}!`;
```

## Testing Considerations

### Add Unique IDs

```typescript
// Add test-friendly IDs
<Button id="submit-user-form" type="submit">Submit</Button>
<input id="user-name-input" {...props} />
```

### Export Helper Functions

```typescript
// Export utilities for testing
export function validateEmail(email: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
}
```

## Documentation

### JSDoc for Complex Functions

```typescript
/**
 * Synchronizes arrays by a key, updating or adding items.
 * @param target - The target array to modify
 * @param source - The source array to sync from
 * @param targetKey - Function to extract key from target item
 * @param sourceKey - Function to extract key from source item
 * @param map - Function to map source to target
 * @returns New array with synchronized items
 */
export function syncArrayUpsertByKey<T, S, K>(params: SyncParams<T, S, K>): T[] {
  // ...
}
```

### Comment Non-Obvious Logic

```typescript
// Remove leading dot from the first non-numeric segment
return `$.data${transformed}`;

// Push current modal to stack if one is open (for nested modals)
if (current.open && current.modal) {
  set((state) => ({ modalStack: [...state.modalStack, current] }));
}
```
