# State Management

This document covers Zustand state management patterns including global stores, slices, and context-based stores.

## Overview

The application uses Zustand for client-side state with a slice-based architecture:

- **Global Store (AppStore)**: Combines multiple slices for app-wide state
- **Slices**: Modular state pieces (ModalSlice, ProfileSlice, NotificationSlice)
- **Context Stores**: Scoped stores for component trees

## Global App Store

### AppStore.ts

```typescript
// src/stores/AppStore.ts
import { create } from "zustand";
import { createModalSlice, type ModalSlice } from "./ModalStores";
import { createSelectors } from "./CreateSelectors";
import {
  createProfileSlice,
  type ProfileSlice
} from "@/modules/administration/submodules/profile-administration/core/slice/ProfileSlice";
import { createNotificationSlice, type NotificationSlice } from "./NotificationSlice";

type AppStore = ModalSlice & ProfileSlice & NotificationSlice;

export const useAppStore = create<AppStore>()((...a) => ({
  ...createModalSlice(...a),
  ...createProfileSlice(...a),
  ...createNotificationSlice(...a)
}));

export const useAppStoreSelector = createSelectors(useAppStore);
```

### Usage

```typescript
import { useAppStore } from "@/stores/AppStore";

// Direct selector
const openModal = useAppStore((state) => state.openModal);
const closeModal = useAppStore((state) => state.closeModal);

// Open a modal
openModal("CreateRole", { title: "Create New Role" });
```

## Creating Slices

### Slice Pattern

```typescript
// src/stores/ModalStores.ts
import type { ReactNode } from "react";
import type { StateCreator } from "zustand";

import type { ModalMap, ModalName } from "@/components/modal/ModalType";
import type { DialogContent } from "@/components/ui/dialog";

type ModalStackItem = {
  title?: string;
  modal: ModalName;
  onClose?: () => void;
  contentProps?: React.ComponentProps<typeof DialogContent>;
  description?: ReactNode;
  props: ModalMap[ModalName];
};

export interface ModalSlice {
  modal: ModalName | null;
  open: boolean;
  props: ModalMap[ModalName] | null;
  contentProps?: React.ComponentProps<typeof DialogContent>;
  modalStack: ModalStackItem[];
  title?: string;
  onClose?: () => void;
  description?: ReactNode;
  onOpenChange?: (open: boolean) => void;

  openModal: <T extends ModalName>(
    modal: T,
    props: {
      contentProps?: React.ComponentProps<typeof DialogContent>;
      title?: string;
      onClose?: () => void;
      description?: ReactNode;
    } & ModalMap[T]
  ) => void;

  closeModal: () => void;
  goBack: () => void;
}

export const createModalSlice: StateCreator<ModalSlice, [], [], ModalSlice> = (set, get) => ({
  modal: null,
  open: false,
  props: null,
  modalStack: [],
  title: undefined,
  onClose: undefined,
  description: undefined,
  contentProps: undefined,

  onOpenChange: (open) => set((state) => ({ ...state, open })),

  closeModal: () => {
    set({
      modal: null,
      open: false,
      props: null,
      modalStack: [],
      title: undefined,
      onClose: undefined,
      description: undefined,
      contentProps: undefined
    });
  },

  goBack: () => {
    const stack = get().modalStack;
    if (stack.length === 0) {
      get().closeModal();
      return;
    }

    const previous = stack[stack.length - 1];
    set(() => ({
      open: true,
      modal: previous.modal,
      props: previous.props,
      title: previous.title,
      onClose: previous.onClose,
      modalStack: stack.slice(0, -1),
      description: previous.description,
      contentProps: previous.contentProps
    }));
  },

  openModal: (modal, props) => {
    const { title, onClose, description, contentProps, ...rest } = props;
    const current = get();

    // Push current modal to stack if one is open
    if (current.open && current.modal) {
      const stackItem: ModalStackItem = {
        modal: current.modal,
        title: current.title,
        props: current.props!,
        onClose: current.onClose,
        description: current.description,
        contentProps: current.contentProps
      };
      set((state) => ({
        modalStack: [...state.modalStack, stackItem]
      }));
    }

    set({
      modal,
      title,
      onClose,
      open: true,
      description,
      props: rest,
      contentProps: contentProps
    });
  }
});
```

### Simple Slice Example

```typescript
// src/stores/NotificationSlice.ts
import type { StateCreator } from "zustand";

export interface NotificationSlice {
  unreadCount: number;
  setUnreadCount: (count: number) => void;
}

export const createNotificationSlice: StateCreator<NotificationSlice, [], [], NotificationSlice> = (
  set
) => ({
  unreadCount: 0,
  setUnreadCount: (count) => set({ unreadCount: count })
});
```

## Auto-Selectors

### CreateSelectors.ts

Automatically creates selectors for each state property:

```typescript
// src/stores/CreateSelectors.ts
import type { StoreApi, UseBoundStore } from "zustand";

type WithSelectors<S> = S extends { getState: () => infer T }
  ? S & { use: { [K in keyof T]: () => T[K] } }
  : never;

export const createSelectors = <S extends UseBoundStore<StoreApi<object>>>(_store: S) => {
  const store = _store as WithSelectors<typeof _store>;
  store.use = {};
  for (const k of Object.keys(store.getState())) {
    (store.use as any)[k] = () => store((s) => s[k as keyof typeof s]);
  }

  return store;
};
```

### Usage

```typescript
import { useAppStoreSelector } from "@/stores/AppStore";

// Instead of: useAppStore((s) => s.open)
const open = useAppStoreSelector.use.open();
const modal = useAppStoreSelector.use.modal();
```

## Context-Based Stores

For stores that need to be scoped to a component tree:

### CreateStoreContext.tsx

```typescript
// src/stores/CreateStoreContext.tsx
import { type UseBoundStore, type StoreApi, useStore } from "zustand";
import { createContext, useContext, useRef, type ReactNode } from "react";

export function createStoreContext<TState>(createStore: () => UseBoundStore<StoreApi<TState>>) {
  const StoreContext = createContext<UseBoundStore<StoreApi<TState>>>(createStore());

  const StoreProvider: React.FC<{ children: ReactNode }> = ({ children }) => {
    const storeRef = useRef<UseBoundStore<StoreApi<TState>>>(null);
    if (!storeRef.current) {
      storeRef.current = createStore();
    }
    return <StoreContext.Provider value={storeRef.current}>{children}</StoreContext.Provider>;
  };

  function useContextStore<T>(selector: (state: TState) => T): T {
    const store = useContext(StoreContext);
    if (!store) throw new Error("Missing StoreProvider in the tree");
    return useStore(store, selector);
  }

  function useStoreApi() {
    const store = useContext(StoreContext);
    if (!store) throw new Error("Missing StoreProvider in the tree");
    return store;
  }

  return [StoreProvider, useContextStore, useStoreApi] as const;
}
```

### Usage

```typescript
import { create } from "zustand";
import { createStoreContext } from "@/stores/CreateStoreContext";

// Define store
interface RowState {
  selectedRows: string[];
  selectRow: (id: string) => void;
  clearSelection: () => void;
}

const createRowStore = () =>
  create<RowState>()((set) => ({
    selectedRows: [],
    selectRow: (id) => set((state) => ({ selectedRows: [...state.selectedRows, id] })),
    clearSelection: () => set({ selectedRows: [] })
  }));

// Create context-based store
export const [RowStoreProvider, useRowStore, useRowStoreApi] = createStoreContext(createRowStore);

// In component tree
<RowStoreProvider>
  <DataTable />
</RowStoreProvider>

// In child component
const selectedRows = useRowStore((s) => s.selectedRows);
const selectRow = useRowStore((s) => s.selectRow);
```

## Modal System

### Modal Type Registry

```typescript
// src/components/modal/ModalType.ts
import type { ComponentType } from "react";

// Map modal names to their props
export interface ModalMap {
  CreateRole: {};
  UpdateRole: { id: string };
  DeleteRole: { id: string; name: string };
  PaginatedRoleProfile: { roleId: string };
}

export type ModalName = keyof ModalMap;

// Map modal names to their components
export const modalRegistry: Record<ModalName, ComponentType<any>> = {
  CreateRole: lazy(
    () =>
      import(
        "@/modules/administration/submodules/role-administration/partials/modal/CreateRoleModal"
      )
  ),
  UpdateRole: lazy(
    () =>
      import(
        "@/modules/administration/submodules/role-administration/partials/modal/UpdateRoleModal"
      )
  ),
  DeleteRole: lazy(
    () =>
      import(
        "@/modules/administration/submodules/role-administration/partials/modal/DeleteRoleModal"
      )
  ),
  PaginatedRoleProfile: lazy(
    () =>
      import(
        "@/modules/administration/submodules/role-administration/partials/modal/PaginatedRoleProfileModal"
      )
  )
};
```

### Modal Container

```typescript
// src/components/modal/ModalContainer.tsx
import { Suspense } from "react";
import { useAppStore } from "@/stores/AppStore";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from "@/components/ui/dialog";
import { modalRegistry } from "./ModalType";

export default function ModalContainer() {
  const { open, modal, props, title, description, contentProps, onOpenChange, closeModal } = useAppStore();

  if (!modal) return null;

  const ModalComponent = modalRegistry[modal];

  return (
    <Dialog open={open} onOpenChange={(isOpen) => !isOpen && closeModal()}>
      <DialogContent {...contentProps}>
        {title && (
          <DialogHeader>
            <DialogTitle>{title}</DialogTitle>
            {description && <DialogDescription>{description}</DialogDescription>}
          </DialogHeader>
        )}
        <Suspense fallback={<div>Loading...</div>}>
          <ModalComponent {...props} />
        </Suspense>
      </DialogContent>
    </Dialog>
  );
}
```

### Opening Modals

```typescript
import { useAppStore } from "@/stores/AppStore";

const CreateRoleButton = () => {
  const openModal = useAppStore((state) => state.openModal);

  const handleClick = () => {
    openModal("CreateRole", {
      title: "Create New Role",
      description: "Fill in the details below"
    });
  };

  return <Button onClick={handleClick}>Create Role</Button>;
};
```

### Closing Modals

```typescript
import { useAppStore } from "@/stores/AppStore";

const CreateRoleModal = () => {
  const closeModal = useAppStore((state) => state.closeModal);
  const goBack = useAppStore((state) => state.goBack);

  // Close all modals
  const handleCancel = () => closeModal();

  // Go back to previous modal (if stacked)
  const handleBack = () => goBack();

  return (
    <div>
      <Button onClick={handleCancel}>Cancel</Button>
      {/* Use goBack for nested modals */}
    </div>
  );
};
```

## Module-Specific Slices

For state specific to a module:

```typescript
// src/modules/administration/submodules/profile-administration/core/slice/ProfileSlice.ts
import type { StateCreator } from "zustand";

export interface ProfileSlice {
  selectedProfile: string | null;
  setSelectedProfile: (id: string | null) => void;
}

export const createProfileSlice: StateCreator<ProfileSlice, [], [], ProfileSlice> = (set) => ({
  selectedProfile: null,
  setSelectedProfile: (id) => set({ selectedProfile: id })
});
```

Then add to AppStore:

```typescript
import { createProfileSlice, type ProfileSlice } from "@/modules/.../ProfileSlice";

type AppStore = ModalSlice & ProfileSlice;

export const useAppStore = create<AppStore>()((...a) => ({
  ...createModalSlice(...a),
  ...createProfileSlice(...a)
}));
```
