# Modules

This document covers module structure and organization patterns for feature-based architecture.

## Overview

Modules encapsulate all code related to a feature or domain:

- **pages/**: Route-level view components
- **partials/**: Reusable module-specific components
- **core/**: Business logic, schemas, columns, slices

## Module Structure

```
modules/
└── [module-name]/
    ├── [ModuleName]Routes.tsx      # Route definitions
    └── submodules/
        └── [feature-name]/
            ├── core/
            │   ├── schema/          # Validation schemas
            │   │   ├── Create[Entity]Schema.ts
            │   │   └── Update[Entity]Schema.ts
            │   ├── columns/         # Table columns
            │   │   └── [Entity]Columns.tsx
            │   ├── slice/           # Zustand slice (for AppStore)
            │   │   └── [Entity]Slice.ts
            │   └── stores/          # Standalone Zustand stores
            │       └── [Entity]Store.ts
            ├── pages/
            │   ├── [Entity]ListPage.tsx
            │   ├── [Entity]CreatePage.tsx
            │   ├── [Entity]DetailPage.tsx
            │   └── [Entity]UpdatePage.tsx
            └── partials/
                ├── button/          # Action buttons
                │   └── Create[Entity]Button.tsx
                ├── modal/           # Modal dialogs
                │   ├── Create[Entity]Modal.tsx
                │   ├── Update[Entity]Modal.tsx
                │   └── Delete[Entity]Modal.tsx
                ├── data-grid/       # Data tables
                │   └── [Entity]DataGrid.tsx
                ├── select/          # Select components
                │   └── [Entity]Select.tsx
                └── column-content/  # Table cell renderers
                    └── [Entity]ActionColumn.tsx
```

## Module Routes

### Route Definition

```typescript
// modules/administration/AdministrationRoutes.tsx
import { lazy } from "react";
import { Navigate, type RouteObject } from "react-router";
import { RouteConstants } from "@/constants/RouteConstants";

// Lazy load pages
const RoleListPage = lazy(
  () => import("./submodules/role-administration/pages/RoleListPage")
);
const RoleDetailPage = lazy(
  () => import("./submodules/role-administration/pages/RoleDetailPage")
);
const ProfileListPage = lazy(
  () => import("./submodules/profile-administration/pages/ProfileListPage")
);

export const AdministrationRoutes: RouteObject[] = [
  {
    index: true,
    element: <Navigate replace to="/error/404" />
  },
  {
    path: RouteConstants.ROLE,
    children: [
      {
        index: true,
        Component: RoleListPage
      },
      {
        path: `:id/${RouteConstants.DETAIL}`,
        Component: RoleDetailPage
      }
    ]
  },
  {
    path: RouteConstants.PROFILE,
    Component: ProfileListPage
  }
];
```

## Core Folder

### Schema

Define validation schemas for forms:

```typescript
// core/schema/CreateRoleSchema.ts
import { s, type SindikaValidator } from "@sindika/validation";
import type { IntlShape } from "react-intl";

export const createRoleSchema = (intl: IntlShape) => {
  const { formatMessage } = intl;
  const moduleName = formatMessage({ id: "MENU.ROLE" });

  const buildLabel = (key: string) => formatMessage({ id: `GLOBAL.FORM.${key}` }, { moduleName });

  return s.object({
    name: s.string().min(1).max(100).label(buildLabel("NAME")).mandatory(),
    code: s.string().max(100).label(buildLabel("CODE")).mandatory(),
    description: s.string().max(255).label(buildLabel("DESCRIPTION")).nullable()
  });
};

export type CreateRoleSchemaType = SindikaValidator.Output<ReturnType<typeof createRoleSchema>>;
```

### Columns

Define table column configurations:

```typescript
// core/columns/RoleColumns.tsx
import { useIntl } from "react-intl";
import type { ColumnDef } from "@tanstack/react-table";
import { DataGridColumnHeader } from "@/components/data-grid/DataGridColumnHeader";
import type { RolePaginatedResponse } from "@/types/role/RolePaginatedResponse";
import RoleActionColumn from "../partials/column-content/RoleActionColumn";

export function useRoleColumns(): ColumnDef<RolePaginatedResponse>[] {
  const { formatMessage } = useIntl();
  const moduleName = formatMessage({ id: "MENU.ROLE" });

  return [
    {
      id: "name",
      accessorKey: "name",
      header: ({ column }) => (
        <DataGridColumnHeader
          column={column}
          title={formatMessage({ id: "GLOBAL.COLUMN.NAME" }, { moduleName })}
        />
      )
    },
    {
      id: "code",
      accessorKey: "code",
      header: ({ column }) => (
        <DataGridColumnHeader
          column={column}
          title={formatMessage({ id: "GLOBAL.COLUMN.CODE" }, { moduleName })}
        />
      )
    },
    {
      id: "description",
      accessorKey: "description",
      enableSorting: false,
      header: ({ column }) => (
        <DataGridColumnHeader
          column={column}
          title={formatMessage({ id: "GLOBAL.COLUMN.DESCRIPTION" }, { moduleName })}
        />
      )
    },
    {
      id: "actions",
      enableSorting: false,
      enableHiding: false,
      cell: ({ row }) => <RoleActionColumn row={row} />
    }
  ];
}
```

### Slice

For module-specific state (when integrating with AppStore):

```typescript
// core/slice/RoleSlice.ts
import type { StateCreator } from "zustand";

export interface RoleSlice {
  selectedRoleId: string | null;
  setSelectedRoleId: (id: string | null) => void;
}

export const createRoleSlice: StateCreator<RoleSlice, [], [], RoleSlice> = (set) => ({
  selectedRoleId: null,
  setSelectedRoleId: (id) => set({ selectedRoleId: id })
});
```

### Store

For standalone module-specific Zustand stores (not integrated with AppStore):

```typescript
// core/stores/PlantBudgetStore.ts
import { create } from "zustand";

type PlantBudgetState = {
  budgetYearId: string | null;
  setBudgetYearId: (budgetYearId: string | null) => void;
};

export const usePlantBudgetStore = create<PlantBudgetState>((set) => ({
  budgetYearId: null,
  setBudgetYearId: (budgetYearId) => set({ budgetYearId })
}));
```

#### Store Usage

```typescript
// In a component
import { usePlantBudgetStore } from "../../core/stores/PlantBudgetStore";

const MyComponent = () => {
  const budgetYearId = usePlantBudgetStore((state) => state.budgetYearId);
  const setBudgetYearId = usePlantBudgetStore((state) => state.setBudgetYearId);

  return (
    <Select
      value={budgetYearId}
      onValueChange={(value) => setBudgetYearId(value)}
    />
  );
};
```

#### When to Use Slice vs Store

| Pattern   | Use Case                                          |
| --------- | ------------------------------------------------- |
| **Slice** | State shared across multiple modules via AppStore |
| **Store** | State isolated to a single module/submodule       |

## Pages

### List Page

```typescript
// pages/RoleListPage.tsx
import { useIntl } from "react-intl";
import Container from "@/components/layout/Container";
import DefaultToolbar from "@/components/toolbar/DefaultToolbar";
import { Card, CardContent } from "@/components/ui/card";
import RoleDataGrid from "../partials/data-grid/RoleDataGrid";
import CreateRoleButton from "../partials/button/CreateRoleButton";

export default function RoleListPage() {
  const { formatMessage } = useIntl();
  const title = formatMessage({ id: "ADMINISTRATION.ROLE.LIST.PAGE.TITLE" });

  return (
    <Container title={title}>
      <Card>
        <DefaultToolbar title={title} tools={<CreateRoleButton />} />
        <CardContent>
          <RoleDataGrid />
        </CardContent>
      </Card>
    </Container>
  );
}
```

### Detail Page

```typescript
// pages/RoleDetailPage.tsx
import { useParams } from "react-router";
import { useIntl } from "react-intl";
import { useOne } from "@/hooks/useQueryToolkit";
import { useBreadcrumbData } from "@/hooks/useBreadcrumbContext";
import Container from "@/components/layout/Container";
import RoleDetailContent from "../partials/RoleDetailContent";

export default function RoleDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { formatMessage } = useIntl();
  const title = formatMessage({ id: "ADMINISTRATION.ROLE.DETAIL.PAGE.TITLE" });

  const { data, isLoading } = useOne({
    resource: "role",
    selectMethod: "getOne",
    getParams: () => ({ pathParam: { id: id! } }),
    queryOptions: { enabled: !!id }
  });

  // Dynamic breadcrumb
  useBreadcrumbData(data?.data?.name ?? "Loading...", isLoading);

  return (
    <Container title={title}>
      <RoleDetailContent data={data?.data} isLoading={isLoading} />
    </Container>
  );
}
```

## Partials

### Button

```typescript
// partials/button/CreateRoleButton.tsx
import { Plus } from "lucide-react";
import { useIntl } from "react-intl";
import { Button } from "@/components/ui/button";
import { useAppStore } from "@/stores/AppStore";

export default function CreateRoleButton() {
  const { formatMessage } = useIntl();
  const openModal = useAppStore((s) => s.openModal);

  const handleClick = () => {
    openModal("CreateRole", {
      title: formatMessage({ id: "ADMINISTRATION.ROLE.CREATE.MODAL.TITLE" })
    });
  };

  return (
    <Button onClick={handleClick}>
      <Plus className="mr-2 h-4 w-4" />
      {formatMessage({ id: "GLOBAL.BUTTON.CREATE" })}
    </Button>
  );
}
```

### Modal

```typescript
// partials/modal/CreateRoleModal.tsx
import { useIntl } from "react-intl";
import { toast } from "sonner";
import { useAppStore } from "@/stores/AppStore";
import { Button } from "@/components/ui/button";
import { DialogFooter } from "@/components/ui/dialog";
import { SindikaFormProvider } from "@/provider/SindikaFormProvider";
import { useSindikaForm } from "@/hooks/useSindikaForm";
import { useCreate, useInvalidation } from "@/hooks/useQueryToolkit";
import { RHFInputField } from "@/components/input-field/RHFInputField";
import { RHFTextAreaField } from "@/components/input-field/RHFTextAreaField";
import { createRoleSchema, type CreateRoleSchemaType } from "../../core/schema/CreateRoleSchema";

export default function CreateRoleModal() {
  const intl = useIntl();
  const closeModal = useAppStore((s) => s.closeModal);
  const invalidation = useInvalidation();

  const schema = createRoleSchema(intl);
  const form = useSindikaForm<CreateRoleSchemaType>({
    schema,
    defaultValues: {
      name: "",
      code: "",
      description: null
    }
  });

  const { mutate, isPending } = useCreate({
    resource: "role",
    selectMethod: "create",
    mutationOptions: {
      onError: (error) => {
        toast.error(error.message);
        form.setServerError(error.error);
      },
      onSuccess: (data) => {
        toast.success(data.message);
        invalidation.invalidatePagination({
          resource: "role",
          selectMethod: "getListPagination"
        });
        closeModal();
      }
    }
  });

  const onSubmit = (data: CreateRoleSchemaType) => {
    mutate({ body: data });
  };

  return (
    <SindikaFormProvider {...form}>
      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
        <RHFInputField {...form.registerWithSchema("name")} />
        <RHFInputField {...form.registerWithSchema("code")} />
        <RHFTextAreaField {...form.registerWithSchema("description")} />

        <DialogFooter>
          <Button type="button" variant="outline" onClick={closeModal}>
            Cancel
          </Button>
          <Button type="submit" disabled={isPending}>
            {isPending ? "Creating..." : "Create"}
          </Button>
        </DialogFooter>
      </form>
    </SindikaFormProvider>
  );
}
```

### Data Grid

```typescript
// partials/data-grid/RoleDataGrid.tsx
import { usePaginationUrl } from "@/hooks/useQueryToolkit";
import { useRoleColumns } from "../../core/columns/RoleColumns";
import DataGridInner from "@/components/data-grid/DataGridInner";

export default function RoleDataGrid() {
  const columns = useRoleColumns();

  const {
    search,
    setSearch,
    items: data,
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
    <DataGridInner
      data={data}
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
  );
}
```

### Action Column

There are two modes for action columns: **Dropdown Mode** and **Button Mode**.

#### Dropdown Mode

Use dropdown when there are many actions or space is limited:

```typescript
// partials/column-content/RoleActionColumn.tsx
import { useNavigate } from "react-router";
import type { Row } from "@tanstack/react-table";
import { MoreHorizontal, Eye, Pencil, Trash } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { useAppStore } from "@/stores/AppStore";
import type { RolePaginatedResponse } from "@/types/role/RolePaginatedResponse";

interface RoleActionColumnProps {
  row: Row<RolePaginatedResponse>;
}

export default function RoleActionColumn({ row }: RoleActionColumnProps) {
  const navigate = useNavigate();
  const openModal = useAppStore((s) => s.openModal);
  const { id, name } = row.original;

  const handleDetail = () => {
    navigate(`${id}/detail`);
  };

  const handleEdit = () => {
    openModal("UpdateRole", { id, title: `Edit ${name}` });
  };

  const handleDelete = () => {
    openModal("DeleteRole", { id, name, title: "Delete Role" });
  };

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="sm">
          <MoreHorizontal className="h-4 w-4" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem onClick={handleDetail}>
          <Eye className="mr-2 h-4 w-4" /> Detail
        </DropdownMenuItem>
        <DropdownMenuItem onClick={handleEdit}>
          <Pencil className="mr-2 h-4 w-4" /> Edit
        </DropdownMenuItem>
        <DropdownMenuItem onClick={handleDelete} className="text-destructive">
          <Trash className="mr-2 h-4 w-4" /> Delete
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
```

#### Button Mode

Use button mode when there are few actions (2-4) and more visibility is preferred:

```typescript
// partials/column-content/UserAction.tsx
import DeleteUserButton from "../button/DeleteUserButton";
import DetailUserButton from "../button/DetailUserButton";
import UpdateUserButton from "../button/UpdateUserButton";

const UserAction = ({ id, name }: { id: string; name: string }) => {
  return (
    <div className="flex flex-col items-center justify-center md:flex-row">
      <DetailUserButton id={id} />
      <UpdateUserButton id={id} />
      <DeleteUserButton id={id} name={name} />
    </div>
  );
};

export default UserAction;
```

#### Action Button Components

Each action button is a separate component with tooltip:

```typescript
// partials/button/UpdateRoleButton.tsx
import { useIntl } from "react-intl";
import { Button } from "@/components/ui/button";
import { useAppStore } from "@/stores/AppStore";
import { Tooltip } from "@/components/ui/tooltip";
import { KeenIcon } from "@/components/keenicons/KeenIcons";

const UpdateRoleButton = ({ id }: { id: string }) => {
  const { formatMessage } = useIntl();
  const openModal = useAppStore((state) => state.openModal);

  const handleOpenModal = () => {
    openModal("roleAdministration.update", {
      id,
      title: formatMessage({ id: "ADMINISTRATION.ROLE.MODAL.FORM.UPDATE.TITLE" }),
      description: formatMessage({ id: "ADMINISTRATION.ROLE.MODAL.FORM.UPDATE.DESCRIPTION" })
    });
  };

  return (
    <Tooltip content={formatMessage({ id: "GLOBAL.BUTTON.EDIT" })}>
      <Button type="button" variant="ghost" size="icon" onClick={handleOpenModal}>
        <KeenIcon icon="notepad-edit" className="text-lg" />
      </Button>
    </Tooltip>
  );
};

export default UpdateRoleButton;
```

#### When to Use Each Mode

| Aspect          | Dropdown Mode        | Button Mode           |
| --------------- | -------------------- | --------------------- |
| Actions count   | 4+ actions           | 2-4 actions           |
| Space usage     | Compact              | More horizontal space |
| Visibility      | Hidden until clicked | Always visible        |
| User experience | Cleaner table        | Faster access         |
| Common buttons  | -                    | Detail, Edit, Delete  |

## Naming Conventions

| Type               | Convention            | Example                    |
| ------------------ | --------------------- | -------------------------- |
| Module folder      | kebab-case            | `role-administration/`     |
| Routes file        | PascalCase            | `AdministrationRoutes.tsx` |
| Page component     | PascalCase + Page     | `RoleListPage.tsx`         |
| Modal component    | PascalCase + Modal    | `CreateRoleModal.tsx`      |
| Button component   | PascalCase + Button   | `CreateRoleButton.tsx`     |
| DataGrid component | PascalCase + DataGrid | `RoleDataGrid.tsx`         |
| Schema file        | PascalCase + Schema   | `CreateRoleSchema.ts`      |
| Columns file       | PascalCase + Columns  | `RoleColumns.tsx`          |
