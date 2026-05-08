# Components

This document covers component patterns including shadcn/ui components, form fields, data grid, layout, and modal system.

## Overview

Components are organized into:

- **ui/**: Base shadcn/ui primitives
- **input-field/**: Form field components with RHF integration
- **data-grid/**: Table components with pagination
- **layout/**: Page structure components
- **modal/**: Global modal system

## shadcn/ui Components

### Installation

```bash
npx shadcn@latest add button dialog input label select table
```

### Common Components

```typescript
// Button with variants
import { Button } from "@/components/ui/button";

<Button variant="default">Primary</Button>
<Button variant="outline">Outline</Button>
<Button variant="destructive">Delete</Button>
<Button variant="ghost">Ghost</Button>
<Button size="sm">Small</Button>
<Button size="lg">Large</Button>
<Button disabled>Disabled</Button>

// Dialog
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter
} from "@/components/ui/dialog";

<Dialog open={open} onOpenChange={setOpen}>
  <DialogContent>
    <DialogHeader>
      <DialogTitle>Modal Title</DialogTitle>
      <DialogDescription>Description text here.</DialogDescription>
    </DialogHeader>
    {/* Content */}
    <DialogFooter>
      <Button onClick={handleSubmit}>Submit</Button>
    </DialogFooter>
  </DialogContent>
</Dialog>

// Card
import { Card, CardHeader, CardTitle, CardContent, CardFooter } from "@/components/ui/card";

<Card>
  <CardHeader>
    <CardTitle>Card Title</CardTitle>
  </CardHeader>
  <CardContent>
    Content here
  </CardContent>
  <CardFooter>
    <Button>Action</Button>
  </CardFooter>
</Card>

// Select
import {
  Select,
  SelectTrigger,
  SelectValue,
  SelectContent,
  SelectItem
} from "@/components/ui/select";

<Select value={value} onValueChange={setValue}>
  <SelectTrigger>
    <SelectValue placeholder="Select option" />
  </SelectTrigger>
  <SelectContent>
    <SelectItem value="option1">Option 1</SelectItem>
    <SelectItem value="option2">Option 2</SelectItem>
  </SelectContent>
</Select>
```

## Form Field Components

### Base Props Interface

```typescript
// src/components/input-field/BaseInputProps.ts
import type { SindikaSchema } from "@sindika/validation";
import type { Control, FieldPath, FieldValues } from "react-hook-form";
import type { BaseResponse } from "@sindika/query-toolkit";
import type { ComponentProps } from "react";
import type InputFieldLabel from "./InputFieldLabel";

export interface BaseRHFInputProps<T extends FieldValues, TMetadata = unknown> {
  name: FieldPath<T>;
  control: Control<T>;
  label?: string;
  mandatory?: boolean;
  isLoading?: boolean;
  placeholder?: string;
  serverError: BaseResponse["error"];
  schema: SindikaSchema<T, TMetadata>;
  labelProps?: Omit<ComponentProps<typeof InputFieldLabel>, "children">;
}
```

### RHFInputField

```typescript
// Complete RHFInputField implementation
import React from "react";
import { Controller, type FieldValues } from "react-hook-form";
import { useInputFieldUtils } from "@/hooks/useSindikaForm";
import type { BaseRHFInputProps } from "./BaseInputProps";
import { Input } from "../ui/input";
import InputFieldLabel from "./InputFieldLabel";
import InputLoaderSkeleton from "./InputLoaderSkeleton";

export interface RHFInputFieldProps<T extends FieldValues>
  extends Omit<React.ComponentProps<"input">, "name">,
    BaseRHFInputProps<T> {}

export function RHFInputField<T extends FieldValues>({
  name,
  label,
  schema,
  control,
  isLoading,
  mandatory,
  labelProps,
  placeholder,
  serverError,
  ...props
}: RHFInputFieldProps<T>) {
  const { defaultPlaceholder, registerInputField } = useInputFieldUtils({ schema, path: name });

  return (
    <Controller
      name={name}
      control={control}
      render={({ field, fieldState }) => {
        const inputField = registerInputField({ fieldState, serverError, mandatory, label });
        return (
          <InputFieldLabel {...inputField} {...labelProps}>
            <InputLoaderSkeleton isLoading={isLoading}>
              <Input
                {...props}
                id={name}
                name={name}
                type={props.type}
                disabled={props.disabled}
                className="pe-10"
                aria-invalid={fieldState.invalid}
                {...(props.type === "file"
                  ? {
                      onChange: (e: React.ChangeEvent<HTMLInputElement>) => {
                        field.onChange(e.target.files?.[0] ?? null);
                      }
                    }
                  : {
                      onChange: (e) => {
                        if (!inputField.mandatory && e.target.value === "") {
                          field.onChange(null);
                          return;
                        }
                        field.onChange(e);
                      },
                      value: field.value ?? ""
                    })}
                onBlur={field.onBlur}
                placeholder={placeholder ?? defaultPlaceholder}
              />
            </InputLoaderSkeleton>
          </InputFieldLabel>
        );
      }}
    />
  );
}
```

### Available RHF Components

| Component                       | Use Case                        |
| ------------------------------- | ------------------------------- |
| `RHFInputField`                 | Text, email, password inputs    |
| `RHFNumericInputField`          | Number inputs                   |
| `RHFMoneyInputField`            | Currency inputs                 |
| `RHFTextAreaField`              | Multi-line text                 |
| `RHFSelectField`                | Static select dropdown          |
| `RHFComboboxField`              | Searchable select               |
| `RHFPaginationComboboxField`    | Paginated searchable select     |
| `RHFCheckboxField`              | Checkboxes                      |
| `RHFSingleDatePickerInputField` | Date picker                     |
| `RHFTimePickerField`            | Time picker                     |
| `RHFFileInputField`             | Single file upload              |
| `RHFFileDropzoneField`          | Drag-drop file upload           |
| `RHFPasswordInputField`         | Password with toggle visibility |
| `RHFPhoneInputField`            | Phone number input              |
| `RHFMultiSelectField`           | Multi-select dropdown           |

## Data Grid Components

### DataGridInner

Main container component:

```typescript
// Usage
import DataGridInner from "@/components/data-grid/DataGridInner";

<DataGridInner
  data={items}
  columns={columns}
  search={search}
  sorting={sorting}
  rowCount={rowCount}
  isLoading={isFetching}
  pagination={pagination}
  onSearchChange={setSearch}
  onSortingChange={onSortingChange}
  onPaginationChange={onPaginationChange}
/>
```

### Props

```typescript
interface DataGridInnerProps<T> {
  data: T[];
  columns: ColumnDef<T>[];
  search: string;
  sorting: SortingState;
  rowCount: number;
  isLoading: boolean;
  pagination: PaginationState;
  onSearchChange: (value: string) => void;
  onSortingChange: OnChangeFn<SortingState>;
  onPaginationChange: OnChangeFn<PaginationState>;
  searchPlaceholder?: string;
  tools?: React.ReactNode;
}
```

### DataGridColumnHeader

Sortable column header:

```typescript
import { DataGridColumnHeader } from "@/components/data-grid/DataGridColumnHeader";

{
  id: "name",
  accessorKey: "name",
  header: ({ column }) => (
    <DataGridColumnHeader column={column} title="Name" />
  )
}
```

### DataGridPagination

Pagination controls:

```typescript
import DataGridPagination from "@/components/data-grid/DataGridPagination";

<DataGridPagination table={table} />
```

## Layout Components

### Container

Page wrapper component:

```typescript
import Container from "@/components/layout/Container";

<Container title="Page Title">
  <Card>
    {/* Page content */}
  </Card>
</Container>
```

### DefaultToolbar

Standard toolbar with search and actions:

```typescript
import DefaultToolbar from "@/components/toolbar/DefaultToolbar";

<DefaultToolbar
  title="List Title"
  tools={<CreateButton />}
/>
```

### AppLayout

Main application layout with sidebar:

```typescript
// Automatically used in protected routes
<AppLayout>
  <Outlet />
</AppLayout>
```

### SuspenseWrapper

Lazy loading boundary:

```typescript
import SuspenseWrapper from "@/components/wrapper/SuspenseWrapper";

<SuspenseWrapper fallback={<PageLoader />}>
  <LazyComponent />
</SuspenseWrapper>
```

## Modal System

### Registering Modals

```typescript
// src/components/modal/ModalType.ts
import { lazy, type ComponentType } from "react";

export interface ModalMap {
  CreateRole: {};
  UpdateRole: { id: string };
  DeleteRole: { id: string; name: string };
  PaginatedRoleProfile: { roleId: string };
}

export type ModalName = keyof ModalMap;

export const modalRegistry: Record<ModalName, ComponentType<any>> = {
  CreateRole: lazy(() => import("@/modules/.../CreateRoleModal")),
  UpdateRole: lazy(() => import("@/modules/.../UpdateRoleModal")),
  DeleteRole: lazy(() => import("@/modules/.../DeleteRoleModal")),
  PaginatedRoleProfile: lazy(() => import("@/modules/.../PaginatedRoleProfileModal"))
};
```

### Opening Modals

```typescript
import { useAppStore } from "@/stores/AppStore";

const openModal = useAppStore((s) => s.openModal);

// Open with props
openModal("UpdateRole", {
  id: roleId,
  title: "Edit Role",
  description: "Update role details",
  contentProps: { className: "max-w-2xl" }
});
```

### Modal Component

```typescript
// Example modal component
export default function UpdateRoleModal({ id }: { id: string }) {
  const closeModal = useAppStore((s) => s.closeModal);

  // Load existing data
  const { data, isLoading } = useOne({
    resource: "role",
    selectMethod: "getOne",
    getParams: () => ({ pathParam: { id } })
  });

  return (
    <form onSubmit={handleSubmit}>
      <RHFInputField {...form.registerWithSchema("name")} isLoading={isLoading} />
      <DialogFooter>
        <Button variant="outline" onClick={closeModal}>Cancel</Button>
        <Button type="submit">Save</Button>
      </DialogFooter>
    </form>
  );
}
```

### Delete Confirmation Modal

```typescript
export default function DeleteRoleModal({ id, name }: { id: string; name: string }) {
  const closeModal = useAppStore((s) => s.closeModal);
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
        closeModal();
      }
    }
  });

  return (
    <div className="space-y-4">
      <p>Are you sure you want to delete <strong>{name}</strong>?</p>
      <DialogFooter>
        <Button variant="outline" onClick={closeModal}>Cancel</Button>
        <Button
          variant="destructive"
          onClick={() => mutate({ pathParam: { id } })}
          disabled={isPending}
        >
          {isPending ? "Deleting..." : "Delete"}
        </Button>
      </DialogFooter>
    </div>
  );
}
```

## Utility Components

### PageLoader

Full page loading state:

```typescript
import PageLoader from "@/components/loader/PageLoader";

<PageLoader />
```

### Skeleton

Loading skeleton:

```typescript
import { Skeleton } from "@/components/ui/skeleton";

<Skeleton className="h-4 w-[200px]" />
<Skeleton className="h-12 w-full" />
```

### Empty State

No data placeholder:

```typescript
import EmptyPlaceholder from "@/components/empty/EmptyPlaceholder";

<EmptyPlaceholder
  title="No data"
  description="No items found matching your search."
  action={<Button>Create New</Button>}
/>
```

## Utility Function: cn

Merge Tailwind classes:

```typescript
import { cn } from "@/lib/utils";

<div className={cn(
  "base-class",
  isActive && "active-class",
  variant === "primary" && "primary-class"
)}>
```
