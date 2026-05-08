# Routing

This document covers routing patterns using React Router v7 with type-safe route definitions.

## Router Setup

### Routes.ts

The main router is created in `src/routing/Routes.ts`:

```typescript
import { createBrowserRouter } from "react-router";
import { buildTypedRoute } from "./TypedRoutes";
import { AppRouting } from "./AppRouting";

export const AppRouter = createBrowserRouter(AppRouting);

export const typedRoute = buildTypedRoute<typeof AppRouting>();
```

### main.tsx Integration

```typescript
import { RouterProvider } from "react-router";
import { AppRouter } from "./routing/Routes";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ThemeProvider>
      <QueryClientProvider client={queryClient}>
        <TranslationProvider>
          <BreadcrumbProvider>
            <NuqsAdapter>
              <RouterProvider router={AppRouter} />
              <Toaster position="top-center" />
            </NuqsAdapter>
          </BreadcrumbProvider>
        </TranslationProvider>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>
);
```

## Route Configuration

### AppRouting.tsx

The root route configuration:

```typescript
import { Navigate, type RouteObject } from "react-router";

import { RouteConstants } from "@/constants/RouteConstants";
import { AuthRoutes } from "@/modules/auth/AuthRoutingSetup";
import PublicRouteCheck from "@/modules/auth/PublicRouteCheck";
import AuthUserInfoCheck from "@/modules/auth/AuthUserInfoCheck";
import SelectRolePage from "@/modules/auth/pages/SelectRolePage";
import { ErrorRoutes } from "@/modules/errors/ErrorsRoutingSetup";

import AppIndexRoute from "./AppIndexRoute";
import { AppProtectedRoutes } from "./AppProtectedRoutes";

export const AppRouting = [
  {
    children: [
      {
        index: true,
        Component: AppIndexRoute
      },
      {
        children: AppProtectedRoutes,
        Component: AuthUserInfoCheck
      },
      {
        Component: SelectRolePage,
        path: RouteConstants.SELECT_ROLE
      },
      {
        path: RouteConstants.AUTH,
        children: AuthRoutes,
        Component: PublicRouteCheck
      },
      {
        path: RouteConstants.ERROR,
        children: ErrorRoutes
      },
      {
        path: "*",
        element: <Navigate replace to="/error/404" />
      }
    ]
  }
] as const satisfies RouteObject[];
```

### AppProtectedRoutes.tsx

Routes that require authentication:

```typescript
import { type RouteObject } from "react-router";

import AppLayout from "@/components/layout/AppLayout";
import { RouteConstants } from "@/constants/RouteConstants";
import SuspenseWrapper from "@/components/wrapper/SuspenseWrapper";
import { AdministrationRoutes } from "@/modules/administration/AdministrationRoutes";
import { MasterRoutes } from "@/modules/master/MasterRoutingSetup";
import { PlanningRoutes } from "@/modules/planning/PlanningRoutingSetup";
import ErrorPageNotAvailable from "@/modules/errors/pages/ErrorPageNotAvailable";

export const AppProtectedRoutes = [
  {
    Component: AppLayout,
    children: [
      {
        Component: SuspenseWrapper,
        children: [
          {
            children: AdministrationRoutes,
            path: RouteConstants.ADMINISTRATION,
            handle: {
              disableBreadcrumb: true
            }
          },
          {
            children: MasterRoutes,
            path: RouteConstants.MASTER,
            handle: {
              disableBreadcrumb: true
            }
          },
          {
            children: PlanningRoutes,
            path: RouteConstants.PLANNING,
            handle: {
              disableBreadcrumb: true
            }
          },
          {
            path: RouteConstants.ROUTE_PAGENOTAVAILABLE,
            Component: ErrorPageNotAvailable
          }
        ]
      }
    ]
  }
] as const satisfies RouteObject[];
```

## Module Routes

### Module Route Definition

Each module defines its routes with lazy loading:

```typescript
// modules/administration/AdministrationRoutes.tsx
import { lazy } from "react";
import { Navigate, type RouteObject } from "react-router";

import { RouteConstants } from "@/constants/RouteConstants";

const RoleListPage = lazy(() => import("./submodules/role-administration/pages/RoleListPage"));
const ProfileListPage = lazy(
  () => import("./submodules/profile-administration/pages/ProfileListPage")
);
const CustomEventListPage = lazy(
  () => import("./submodules/custom-event/pages/CustomEventListPage")
);

export const AdministrationRoutes: RouteObject[] = [
  {
    index: true,
    element: <Navigate replace to="/error/404" />
  },
  {
    Component: RoleListPage,
    path: RouteConstants.ROLE
  },
  {
    Component: ProfileListPage,
    path: RouteConstants.PROFILE
  },
  {
    Component: CustomEventListPage,
    path: RouteConstants.CUSTOM_EVENT
  }
];
```

## Route Constants

### RouteConstants.ts

Centralized route path definitions:

```typescript
export class RouteConstants {
  // Base paths
  static readonly AUTH = "auth";
  static readonly ERROR = "error";
  static readonly ADMINISTRATION = "administration";
  static readonly MASTER = "master";
  static readonly PLANNING = "planning";

  // Auth paths
  static readonly LOGIN = "login";
  static readonly CALLBACK = "callback";
  static readonly SELECT_ROLE = "select-role";

  // Common paths
  static readonly DETAIL = "detail";
  static readonly CREATE = "create";
  static readonly UPDATE = "update";

  // Feature paths
  static readonly ROLE = "role";
  static readonly PROFILE = "profile";
  static readonly USER = "user";
  static readonly CUSTOM_EVENT = "custom-event";

  // Computed paths
  static readonly AUTH_LOGIN = `${RouteConstants.AUTH}/${RouteConstants.LOGIN}`;
  static readonly AUTH_CALLBACK = `${RouteConstants.AUTH}/${RouteConstants.CALLBACK}`;

  // Error pages
  static readonly ROUTE_PAGENOTAVAILABLE = "page-not-available";
}
```

## Type-Safe Routes

### TypedRoutes.ts

Provides compile-time type checking for route paths:

```typescript
import type { RouteObject } from "react-router";

// Extract all possible paths from route configuration
type ExtractPaths<
  T extends readonly RouteObject[],
  Prefix extends string = ""
> = T extends readonly [infer First, ...infer Rest]
  ? First extends { path: infer P; children?: infer C }
    ? P extends string
      ? C extends readonly RouteObject[]
        ?
            | `${Prefix}${P}`
            | ExtractPaths<C, `${Prefix}${P}/`>
            | (Rest extends readonly RouteObject[] ? ExtractPaths<Rest, Prefix> : never)
        :
            | `${Prefix}${P}`
            | (Rest extends readonly RouteObject[] ? ExtractPaths<Rest, Prefix> : never)
      : C extends readonly RouteObject[]
        ?
            | ExtractPaths<C, Prefix>
            | (Rest extends readonly RouteObject[] ? ExtractPaths<Rest, Prefix> : never)
        : Rest extends readonly RouteObject[]
          ? ExtractPaths<Rest, Prefix>
          : never
    : never
  : never;

// Clean up paths
type CleanPath<T extends string> = T extends `/${infer Rest}` ? Rest : T;
type AllRoutes<T extends readonly RouteObject[]> = CleanPath<ExtractPaths<T>>;

// Route function type
type RouteFunction<Routes extends string> = <P extends string>(path: `/${Routes}` | P) => string;

// Build the route function
export function buildTypedRoute<T extends readonly RouteObject[]>(): RouteFunction<AllRoutes<T>> {
  return (path: string) => path;
}

export type ValidRoutes<T extends readonly RouteObject[]> = AllRoutes<T>;
```

### Usage

```typescript
import { typedRoute } from "@/routing/Routes";

// Type-safe route navigation
const path = typedRoute(`/administration/role`);
navigate(typedRoute(`/master/user/${userId}`));
```

## Index Route

### AppIndexRoute.tsx

Handles initial navigation based on user menu access:

```typescript
import { useEffect } from "react";
import { Navigate, useNavigate } from "react-router";

import { getDeepestPath } from "@/lib/utils";
import { useOne } from "@/hooks/useQueryToolkit";
import TokenService from "@/api/services/TokenService";
import PageLoader from "@/components/loader/PageLoader";
import { AppConstants } from "@/constants/AppConstants";
import { RouteConstants } from "@/constants/RouteConstants";
import ErrorPageNotAvailable from "@/modules/errors/pages/ErrorPageNotAvailable";
import ErrorSomethingWentWrong from "@/modules/errors/pages/ErrorSomethingWentWrong";

export default function AppIndexRoute() {
  const isLoggedIn = TokenService.getIsCookieExist();
  const navigate = useNavigate();

  const {
    data: menuData,
    isLoading: isLoadingMenu,
    isSuccess
  } = useOne({
    resource: "menu",
    selectMethod: "getList",
    queryOptions: {
      enabled: isLoggedIn,
      staleTime: Infinity
    }
  });

  useEffect(() => {
    if (isSuccess) {
      const first = menuData.data?.at(0);
      const hasRedirected = localStorage.getItem(AppConstants.REDIRECTED_FLAG) === "true";
      if (hasRedirected || !first) return;

      const firstPath = getDeepestPath(first);
      if (!firstPath) return;

      navigate(firstPath, { replace: true });
      localStorage.setItem(AppConstants.REDIRECTED_FLAG, "true");
    }
  }, [isSuccess]);

  if (!isLoggedIn) {
    return <Navigate replace to={RouteConstants.AUTH} />;
  }

  if (isLoadingMenu) {
    return <PageLoader />;
  }

  if (!menuData?.data) {
    return <ErrorSomethingWentWrong />;
  }

  const first = menuData?.data?.at(0);
  const firstPath = first ? getDeepestPath(first) : undefined;

  if (firstPath) {
    return <Navigate replace to={firstPath} />;
  }

  return <ErrorPageNotAvailable />;
}
```

## Route Metadata (handle)

Use `handle` for route metadata:

```typescript
{
  children: AdministrationRoutes,
  path: RouteConstants.ADMINISTRATION,
  handle: {
    disableBreadcrumb: true,
    title: "Administration"
  }
}
```

Access in components:

```typescript
import { useMatches } from "react-router";

const matches = useMatches();
const currentRoute = matches[matches.length - 1];
const { disableBreadcrumb, title } = currentRoute.handle || {};
```

## Navigation Patterns

### Programmatic Navigation

```typescript
import { useNavigate } from "react-router";

const navigate = useNavigate();

// Navigate to path
navigate("/administration/role");

// Navigate with replace
navigate("/auth", { replace: true });

// Navigate back
navigate(-1);
```

### Link Component

```typescript
import { Link } from "react-router";

<Link to="/administration/role">Go to Roles</Link>
```

### NavLink for Active State

```typescript
import { NavLink } from "react-router";

<NavLink
  to="/administration/role"
  className={({ isActive }) => isActive ? "active" : ""}
>
  Roles
</NavLink>
```
