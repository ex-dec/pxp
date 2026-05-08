import { useIntl } from "react-intl";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Users as UsersIcon, Shield, ShieldCheck, UserPlus } from "lucide-react";
import { useOne, useCreate, useInvalidation } from "@/hooks/useQueryToolkit";
import { useAppStore } from "@/stores/AppStore";
import TokenService from "@/api/services/TokenService";
import type { UserResponse } from "@/types/user/UserResponse";
import { toast } from "sonner";

export default function UsersPage() {
  const { formatMessage } = useIntl();
  const invalidation = useInvalidation();
  const openModal = useAppStore((s) => s.openModal);

  const { data, isError } = useOne({
    resource: "user",
    selectMethod: "getList",
    params: { pathParam: {}, body: {} },
    queryOptions: { enabled: TokenService.getIsCookieExist() }
  });

  const users = (data as unknown as { data: UserResponse[] } | undefined)?.data ?? [];

  // Decode JWT to get current user's ID for self-protection
  const getCurrentUserId = (): string => {
    try {
      const token = TokenService.getAccessToken();
      if (!token) return "";
      const payload = JSON.parse(atob(token.split(".")[1]));
      // ASP.NET Core Identity uses ClaimTypes.NameIdentifier which maps to this claim key
      return (
        payload["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"] ??
        payload["sub"] ??
        payload["nameid"] ??
        ""
      );
    } catch {
      return "";
    }
  };

  const currentUserId = getCurrentUserId();

  const { mutate: updateRole, isPending } = useCreate({
    resource: "user",
    selectMethod: "updateRole",
    mutationOptions: {
      onSuccess: (_, variables) => {
        const vars = variables as { pathParam: { id: string }; body: { role: string } };
        const newRole = vars.body.role;
        toast.success(
          formatMessage({ id: "USER.ROLE.UPDATE.SUCCESS" }, { role: newRole })
        );
        invalidation.invalidateOne({ resource: "user", selectMethod: "getList" });
      },
      onError: (err: unknown) => {
        toast.error(
          (err as { message?: string })?.message ??
            formatMessage({ id: "USER.ROLE.UPDATE.ERROR" })
        );
      }
    }
  });

  const handleToggleRole = (user: UserResponse) => {
    const newRole = user.role === "Admin" ? "User" : "Admin";
    updateRole({ pathParam: { id: user.id }, body: { role: newRole } });
  };

  const getRoleBadge = (role: string) => {
    if (role === "Admin") {
      return (
        <Badge className="bg-purple-50 dark:bg-purple-900/20 text-purple-700 dark:text-purple-300 border-purple-200 dark:border-purple-800 flex items-center gap-1 w-fit">
          <ShieldCheck className="h-3 w-3" />
          {formatMessage({ id: "USER.ROLE.ADMIN" })}
        </Badge>
      );
    }
    return (
      <Badge
        variant="outline"
        className="bg-blue-50 dark:bg-blue-900/20 text-blue-700 dark:text-blue-300 border-blue-200 dark:border-blue-800"
      >
        {formatMessage({ id: "USER.ROLE.USER" })}
      </Badge>
    );
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h2 className="text-3xl sm:text-4xl font-bold tracking-tight gradient-text">
            {formatMessage({ id: "USER.TITLE" })}
          </h2>
          <p className="text-muted-foreground mt-1">{formatMessage({ id: "USER.SUBTITLE" })}</p>
        </div>
        <div className="flex items-center gap-3">
          <div className="flex items-center space-x-2 text-sm text-blue-600 dark:text-blue-400 bg-blue-50 dark:bg-blue-900/20 px-4 py-2 rounded-full w-fit">
            <Shield className="h-4 w-4" />
            <span className="font-medium">{formatMessage({ id: "USER.ADMIN_ACCESS" })}</span>
          </div>
          <Button
            onClick={() => openModal("CreateUser", { title: formatMessage({ id: "USER.CREATE.TITLE" }) })}
            className="gradient-primary shadow-lg hover:shadow-xl transition-all duration-200"
          >
            <UserPlus className="h-4 w-4 mr-2" />
            {formatMessage({ id: "USER.CREATE.BUTTON" })}
          </Button>
        </div>
      </div>

      {isError && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-900/20 border border-red-200 dark:border-red-800">
          <p className="text-red-700 dark:text-red-400 font-medium">
            {formatMessage({ id: "USER.ERROR" })}
          </p>
        </div>
      )}

      <div>
        <Card className="border-0 shadow-xl bg-gradient-to-br from-white to-gray-50 dark:from-gray-800 dark:to-gray-900">
          <CardHeader>
            <CardTitle className="text-xl font-bold gradient-text flex items-center gap-2">
              <UsersIcon className="h-5 w-5" />
              {formatMessage({ id: "USER.REGISTERED_USERS" })}
            </CardTitle>
          </CardHeader>
          <CardContent>
            <div className="overflow-x-auto -mx-6 sm:mx-0">
              <div className="inline-block min-w-full align-middle">
                <Table>
                  <TableHeader>
                    <TableRow className="border-gray-200 dark:border-gray-700">
                      <TableHead className="font-semibold">
                        {formatMessage({ id: "USER.TABLE.EMAIL" })}
                      </TableHead>
                      <TableHead className="font-semibold hidden sm:table-cell">
                        {formatMessage({ id: "USER.TABLE.USERNAME" })}
                      </TableHead>
                      <TableHead className="font-semibold hidden md:table-cell">
                        {formatMessage({ id: "USER.TABLE.ID" })}
                      </TableHead>
                      <TableHead className="font-semibold">
                        {formatMessage({ id: "USER.TABLE.ROLE" })}
                      </TableHead>
                      <TableHead className="font-semibold text-right">
                        {formatMessage({ id: "USER.TABLE.ACTIONS" })}
                      </TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {users.length === 0 ? (
                      <TableRow>
                        <TableCell colSpan={5} className="text-center h-32">
                          <div className="flex flex-col items-center justify-center space-y-3">
                            <div className="w-16 h-16 rounded-full bg-gradient-to-br from-gray-100 to-gray-200 dark:from-gray-700 dark:to-gray-800 flex items-center justify-center">
                              <UsersIcon className="h-8 w-8 text-gray-400" />
                            </div>
                            <p className="text-muted-foreground">
                              {formatMessage({ id: "USER.EMPTY" })}
                            </p>
                          </div>
                        </TableCell>
                      </TableRow>
                    ) : (
                      users.map((user) => {
                        const isSelf = user.id === currentUserId;
                        const isAdmin = user.role === "Admin";

                        return (
                          <TableRow
                            key={user.id}
                            className="border-gray-200 dark:border-gray-700 hover:bg-gray-50 dark:hover:bg-gray-700/30 transition-colors"
                          >
                            <TableCell className="font-medium">
                              <div className="flex items-center gap-2">
                                <div className="w-2 h-2 rounded-full bg-gradient-to-br from-green-400 to-emerald-500" />
                                {user.email}
                                {isSelf && (
                                  <span className="text-xs text-muted-foreground">
                                    ({formatMessage({ id: "USER.LABEL.YOU" })})
                                  </span>
                                )}
                              </div>
                            </TableCell>
                            <TableCell className="hidden sm:table-cell">{user.userName}</TableCell>
                            <TableCell className="font-mono text-xs hidden md:table-cell text-muted-foreground">
                              {user.id.substring(0, 8)}...
                            </TableCell>
                            <TableCell>{getRoleBadge(user.role)}</TableCell>
                            <TableCell className="text-right">
                              {isSelf ? (
                                // Can't change own role
                                <span className="text-xs text-muted-foreground italic">
                                  {formatMessage({ id: "USER.ROLE.SELF_PROTECTED" })}
                                </span>
                              ) : isAdmin ? (
                                // Opsi A: Admin rows are locked — no demotion via UI
                                <span className="text-xs text-muted-foreground italic flex items-center justify-end gap-1">
                                  <ShieldCheck className="h-3 w-3" />
                                  {formatMessage({ id: "USER.ROLE.ADMIN_LOCKED" })}
                                </span>
                              ) : (
                                // Promote User → Admin
                                <Button
                                  variant="outline"
                                  size="sm"
                                  disabled={isPending}
                                  onClick={() => handleToggleRole(user)}
                                  className="text-purple-600 border-purple-300 hover:bg-purple-50 dark:text-purple-400 dark:border-purple-700 dark:hover:bg-purple-900/20"
                                >
                                  <span className="flex items-center gap-1">
                                    <ShieldCheck className="h-3 w-3" />
                                    {formatMessage({ id: "USER.ROLE.PROMOTE" })}
                                  </span>
                                </Button>
                              )}
                            </TableCell>
                          </TableRow>
                        );
                      })
                    )}
                  </TableBody>
                </Table>
              </div>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
