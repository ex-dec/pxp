import { Outlet, Navigate } from "react-router";
import TokenService from "@/api/services/TokenService";
import { RouteConstants } from "@/constants/RouteConstants";

export default function AuthLayout() {
  if (TokenService.getIsCookieExist()) {
    return <Navigate to={`/${RouteConstants.DASHBOARD}`} replace />;
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-gray-50 dark:bg-gray-900">
      <div className="w-full max-w-md space-y-8 px-4 sm:px-6 lg:px-8">
        <Outlet />
      </div>
    </div>
  );
}
