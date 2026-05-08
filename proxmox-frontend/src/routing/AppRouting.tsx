import { lazy } from "react";
import { Navigate, type RouteObject } from "react-router";
import { RouteConstants } from "@/constants/RouteConstants";
import AuthLayout from "@/layouts/AuthLayout";
import DashboardLayout from "@/layouts/DashboardLayout";

const LoginPage = lazy(() => import("@/modules/auth/pages/LoginPage"));
const DashboardPage = lazy(() => import("@/modules/dashboard/pages/DashboardPage"));
const ServersPage = lazy(() => import("@/modules/server-management/pages/ServersPage"));
const UsersPage = lazy(() => import("@/modules/user-management/pages/UsersPage"));

export const AppProtectedRoutes: RouteObject[] = [
  {
    Component: DashboardLayout,
    children: [
      {
        index: true,
        element: <Navigate replace to={`/${RouteConstants.DASHBOARD}`} />
      },
      {
        path: RouteConstants.DASHBOARD,
        Component: DashboardPage
      },
      {
        path: RouteConstants.SERVERS,
        Component: ServersPage
      },
      {
        path: RouteConstants.USERS,
        Component: UsersPage
      }
    ]
  }
];

export const AppRouting: RouteObject[] = [
  {
    path: RouteConstants.AUTH,
    Component: AuthLayout,
    children: [
      {
        index: true,
        element: <Navigate replace to={RouteConstants.LOGIN} />
      },
      {
        path: RouteConstants.LOGIN,
        Component: LoginPage
      }
    ]
  },
  ...AppProtectedRoutes,
  {
    path: "*",
    element: <Navigate replace to={`/${RouteConstants.AUTH}/${RouteConstants.LOGIN}`} />
  }
];
