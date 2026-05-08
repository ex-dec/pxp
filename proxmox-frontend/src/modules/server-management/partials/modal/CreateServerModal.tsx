import { useIntl } from "react-intl";
import { useForm, useWatch } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { useState, useRef, useEffect } from "react";
import { createPortal } from "react-dom";
import { Plus, Server as ServerIcon, Edit, Trash2, Play, Square, RotateCw, MoreVertical, KeyRound } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import {
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Label } from "@/components/ui/label";
import { useAppStore } from "@/stores/AppStore";
import { useCreate, useOne, useInvalidation } from "@/hooks/useQueryToolkit";
import TokenService from "@/api/services/TokenService";
import type { ServerResponse } from "@/types/server/ServerResponse";
import type { NetworkInfoResponse } from "@/types/server/NetworkInfoResponse";

// Fix zod coerce issue: use z.number() + valueAsNumber for inputs instead of z.coerce.number()
const createServerSchema = z
  .object({
    name: z.string().min(3, "Name must be at least 3 characters"),
    cores: z.number().min(1).max(8),
    ram: z.number().min(512),
    disk: z.number().min(5),
    ciUser: z.string().min(1, "Username is required"),
    ciPassword: z.string().optional(),
    networkType: z.enum(["dhcp", "static"]),
    ipAddress: z.string().optional(),
    gateway: z.string().optional()
  })
  .refine(
    (data) => {
      if (data.networkType === "static") {
        return !!data.ipAddress && !!data.gateway;
      }
      return true;
    },
    {
      message: "IP Address and Gateway are required for Static IP",
      path: ["ipAddress"] // Error will show on ipAddress
    }
  );

type CreateServerForm = z.infer<typeof createServerSchema>;

export default function CreateServerModal() {
  const { formatMessage } = useIntl();
  const closeModal = useAppStore((s) => s.closeModal);
  const invalidation = useInvalidation();

  const {
    register,
    handleSubmit,
    reset,
    control,
    setValue,
    formState: { errors, isSubmitting }
  } = useForm<CreateServerForm>({
    resolver: zodResolver(createServerSchema),
    defaultValues: {
      name: "",
      cores: 2,
      ram: 2048,
      disk: 20,
      ciUser: "ubuntu",
      ciPassword: "",
      networkType: "dhcp",
      ipAddress: "",
      gateway: ""
    }
  });

  const networkType = useWatch({ control, name: "networkType" });

  const { data: networkData, isLoading: isNetworkLoading } = useOne({
    resource: "server",
    selectMethod: "getNetworkInfo",
    params: {},
    queryOptions: {
      enabled: networkType === "static"
    }
  });

  const networkInfo = (networkData as unknown as { data: NetworkInfoResponse })?.data;

  useEffect(() => {
    if (networkInfo?.gateway) {
      setValue("gateway", networkInfo.gateway);
    }
  }, [networkInfo, setValue]);

  const { mutate, isPending } = useCreate({
    resource: "server",
    selectMethod: "create",
    mutationOptions: {
      onSuccess: () => {
        toast.success(formatMessage({ id: "SERVER.CREATE.SUCCESS" }));
        invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
        reset();
        closeModal();
      },
      onError: (err) => {
        toast.error(
          (err as { message?: string })?.message ?? formatMessage({ id: "SERVER.CREATE.ERROR" })
        );
      }
    }
  });

  const onSubmit = (data: CreateServerForm) => {
    mutate({ pathParam: {}, body: data });
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-2xl gradient-text">
          {formatMessage({ id: "SERVER.CREATE.TITLE" })}
        </DialogTitle>
        <DialogDescription className="text-base">
          {formatMessage({ id: "SERVER.CREATE.DESC" })}
        </DialogDescription>
      </DialogHeader>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-5 py-4">
        <div className="grid gap-3">
          <Label htmlFor="name" className="text-sm font-semibold">
            {formatMessage({ id: "SERVER.FORM.NAME" })}
          </Label>
          <Input
            id="name"
            {...register("name")}
            placeholder={formatMessage({ id: "SERVER.FORM.NAME.PLACEHOLDER" })}
            className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
          />
          {errors.name && <p className="text-sm text-red-500">{errors.name.message}</p>}
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div className="grid gap-3">
            <Label htmlFor="cores" className="text-sm font-semibold">
              {formatMessage({ id: "SERVER.FORM.CORES" })}
            </Label>
            <Input
              id="cores"
              type="number"
              {...register("cores", { valueAsNumber: true })}
              className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
            />
          </div>
          <div className="grid gap-3">
            <Label htmlFor="ram" className="text-sm font-semibold">
              {formatMessage({ id: "SERVER.FORM.RAM" })}
            </Label>
            <Input
              id="ram"
              type="number"
              {...register("ram", { valueAsNumber: true })}
              className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
            />
          </div>
          <div className="grid gap-3">
            <Label htmlFor="disk" className="text-sm font-semibold">
              {formatMessage({ id: "SERVER.FORM.DISK" })}
            </Label>
            <Input
              id="disk"
              type="number"
              {...register("disk", { valueAsNumber: true })}
              className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
            />
          </div>
        </div>

        {/* Cloud-Init Section */}
        <div className="pt-4 border-t border-gray-200 dark:border-gray-700 space-y-4">
          <h3 className="text-sm font-semibold text-gray-700 dark:text-gray-300">
            {formatMessage({ id: "SERVER.CREATE.CLOUD_INIT" })}
          </h3>
          
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="grid gap-3">
              <Label htmlFor="ciUser" className="text-sm font-semibold">
                {formatMessage({ id: "SERVER.CREATE.CIUSER" })}
              </Label>
              <Input
                id="ciUser"
                {...register("ciUser")}
                className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
              />
              {errors.ciUser && <p className="text-sm text-red-500">{errors.ciUser.message}</p>}
            </div>
            <div className="grid gap-3">
              <Label htmlFor="ciPassword" className="text-sm font-semibold">
                {formatMessage({ id: "SERVER.CREATE.CIPASSWORD" })}
              </Label>
              <Input
                id="ciPassword"
                type="password"
                {...register("ciPassword")}
                className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
              />
            </div>
          </div>

          <div className="grid gap-3 pt-2">
            <Label htmlFor="networkType" className="text-sm font-semibold">
              {formatMessage({ id: "SERVER.CREATE.NETWORK_TYPE" })}
            </Label>
            <select
              id="networkType"
              {...register("networkType")}
              className="h-11 w-full rounded-md border border-gray-300 bg-white px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary dark:border-gray-600 dark:bg-gray-900"
            >
              <option value="dhcp">{formatMessage({ id: "SERVER.CREATE.NETWORK_DHCP" })}</option>
              <option value="static">{formatMessage({ id: "SERVER.CREATE.NETWORK_STATIC" })}</option>
            </select>
          </div>

          {networkType === "static" && (
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 animate-in fade-in slide-in-from-top-2 duration-300">
              <div className="grid gap-3">
                <Label htmlFor="ipAddress" className="text-sm font-semibold flex items-center justify-between">
                  <span>{formatMessage({ id: "SERVER.CREATE.IP_ADDRESS" })}</span>
                  {isNetworkLoading && <span className="text-xs text-muted-foreground animate-pulse">Loading...</span>}
                </Label>
                {networkInfo && networkInfo.availableIps.length > 0 ? (
                  <select
                    id="ipAddress"
                    {...register("ipAddress")}
                    className="h-11 w-full rounded-md border border-gray-300 bg-white px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary dark:border-gray-600 dark:bg-gray-900"
                  >
                    <option value="">{formatMessage({ id: "SERVER.CREATE.IP_ADDRESS_SELECT" })}</option>
                    {networkInfo.availableIps.map(ip => (
                      <option key={ip} value={`${ip}${networkInfo.subnetSuffix}`}>
                        {ip}{networkInfo.subnetSuffix}
                      </option>
                    ))}
                  </select>
                ) : (
                  <Input
                    id="ipAddress"
                    placeholder="192.168.1.50/24"
                    {...register("ipAddress")}
                    className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
                  />
                )}
                {errors.ipAddress && <p className="text-sm text-red-500">{errors.ipAddress.message}</p>}
                
                {networkInfo && (
                  <p className="text-xs text-muted-foreground mt-1">
                    {formatMessage({ id: "SERVER.CREATE.IP_AVAILABLE_HINT" }, {
                      available: networkInfo.availableIps.length,
                      total: networkInfo.availableIps.length + networkInfo.usedIps.length
                    })}
                  </p>
                )}
              </div>
              <div className="grid gap-3">
                <Label htmlFor="gateway" className="text-sm font-semibold">
                  {formatMessage({ id: "SERVER.CREATE.GATEWAY" })}
                </Label>
                <Input
                  id="gateway"
                  placeholder="192.168.1.1"
                  {...register("gateway")}
                  className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary bg-gray-50 dark:bg-gray-800"
                  readOnly={!!networkInfo?.gateway}
                />
              </div>
            </div>
          )}
        </div>

        <DialogFooter className="pt-6 border-t border-gray-200 dark:border-gray-700">
          <Button type="button" variant="outline" onClick={closeModal}>
            {formatMessage({ id: "GLOBAL.BUTTON.CANCEL" })}
          </Button>
          <Button
            type="submit"
            disabled={isSubmitting || isPending}
            className="gradient-primary shadow-lg hover:shadow-xl transition-all duration-200 w-full sm:w-auto"
          >
            {isPending
              ? formatMessage({ id: "SERVER.CREATE.SUBMITTING" })
              : formatMessage({ id: "SERVER.CREATE" })}
          </Button>
        </DialogFooter>
      </form>
    </>
  );
}

// ─── ActionDropdown ─────────────────────────────────────────────────────────────

function ActionDropdown({ onEdit, onDelete, onResetPassword, formatMessage }: { onEdit: () => void; onDelete: () => void; onResetPassword: () => void; formatMessage: any }) {
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLButtonElement>(null);
  const dropdownRef = useRef<HTMLDivElement>(null);
  const [coords, setCoords] = useState({ top: 0, left: 0 });

  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (ref.current && ref.current.contains(e.target as Node)) return;
      if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    
    // Tutup dropdown jika terjadi scroll pada elemen mana pun (mencegah dropdown melayang)
    const handleScroll = () => setOpen(false);

    document.addEventListener("mousedown", handleClickOutside);
    window.addEventListener("scroll", handleScroll, true);
    window.addEventListener("resize", handleScroll);

    return () => {
      document.removeEventListener("mousedown", handleClickOutside);
      window.removeEventListener("scroll", handleScroll, true);
      window.removeEventListener("resize", handleScroll);
    };
  }, []);

  const toggleOpen = () => {
    if (!open && ref.current) {
      const rect = ref.current.getBoundingClientRect();
      // Menghitung posisi absolute fixed: w-36 = 144px width
      setCoords({
        top: rect.bottom + 4,
        left: rect.right - 144
      });
    }
    setOpen(!open);
  };

  return (
    <>
      <Button
        ref={ref}
        variant="ghost"
        size="icon"
        onClick={toggleOpen}
        className="h-8 w-8 text-gray-500 hover:text-gray-700 hover:bg-gray-100 dark:text-gray-400 dark:hover:text-gray-200 dark:hover:bg-gray-800"
      >
        <MoreVertical className="h-4 w-4" />
      </Button>
      {open &&
        createPortal(
          <div
            ref={dropdownRef}
            className="fixed bg-white dark:bg-gray-900 rounded-md shadow-lg border border-gray-200 dark:border-gray-800 z-[9999] overflow-hidden animate-in fade-in zoom-in duration-150"
            style={{ top: coords.top, left: coords.left, width: '144px' }}
          >
            <button
              onClick={() => {
                setOpen(false);
                onEdit();
              }}
              className="w-full text-left px-4 py-2.5 text-sm flex items-center gap-2 text-gray-700 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-800 transition-colors"
            >
              <Edit className="h-4 w-4 text-blue-500" />
              {formatMessage({ id: "SERVER.UPDATE" })}
            </button>
            <button
              onClick={() => {
                setOpen(false);
                onResetPassword();
              }}
              className="w-full text-left px-4 py-2.5 text-sm flex items-center gap-2 text-yellow-600 dark:text-yellow-400 hover:bg-yellow-50 dark:hover:bg-yellow-900/20 transition-colors"
            >
              <KeyRound className="h-4 w-4" />
              {formatMessage({ id: "SERVER.RESET_PASSWORD" })}
            </button>
            <button
              onClick={() => {
                setOpen(false);
                onDelete();
              }}
              className="w-full text-left px-4 py-2.5 text-sm flex items-center gap-2 text-red-600 dark:text-red-500 hover:bg-red-50 dark:hover:bg-red-900/20 transition-colors"
            >
              <Trash2 className="h-4 w-4" />
              {formatMessage({ id: "SERVER.DELETE" })}
            </button>
          </div>,
          document.body
        )}
    </>
  );
}

// ─── ServersPage ─────────────────────────────────────────────────────────────

export function ServersPage() {
  const { formatMessage } = useIntl();
  const openModal = useAppStore((s) => s.openModal);

  const { data } = useOne({
    resource: "server",
    selectMethod: "getList",
    params: { pathParam: {}, body: {} },
    queryOptions: { enabled: TokenService.getIsCookieExist() }
  });

  const servers = (data as unknown as { data: ServerResponse[] } | undefined)?.data ?? [];

  const invalidation = useInvalidation();

  const handleActionSuccess = (messageId: string) => {
    toast.success(formatMessage({ id: messageId }));
    invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
  };

  const handleActionError = (err: unknown, defaultMessageId: string) => {
    toast.error(
      (err as { message?: string })?.message ?? formatMessage({ id: defaultMessageId })
    );
  };

  const { mutate: startServer, isPending: isStarting } = useCreate({
    resource: "server",
    selectMethod: "start",
    mutationOptions: {
      onSuccess: () => handleActionSuccess("SERVER.START.SUCCESS"),
      onError: (err) => handleActionError(err, "SERVER.START.ERROR")
    }
  });

  const { mutate: stopServer, isPending: isStopping } = useCreate({
    resource: "server",
    selectMethod: "stop",
    mutationOptions: {
      onSuccess: () => handleActionSuccess("SERVER.STOP.SUCCESS"),
      onError: (err) => handleActionError(err, "SERVER.STOP.ERROR")
    }
  });

  const { mutate: restartServer, isPending: isRestarting } = useCreate({
    resource: "server",
    selectMethod: "restart",
    mutationOptions: {
      onSuccess: () => handleActionSuccess("SERVER.RESTART.SUCCESS"),
      onError: (err) => handleActionError(err, "SERVER.RESTART.ERROR")
    }
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h2 className="text-3xl sm:text-4xl font-bold tracking-tight gradient-text">
            {formatMessage({ id: "SERVER.TITLE" })}
          </h2>
          <p className="text-muted-foreground mt-1">{formatMessage({ id: "SERVER.SUBTITLE" })}</p>
        </div>
        <Button
          onClick={() =>
            openModal("CreateServer", { title: formatMessage({ id: "SERVER.CREATE.TITLE" }) })
          }
          className="gradient-primary shadow-lg hover:shadow-xl transition-all duration-200 hover:scale-105 w-full sm:w-auto"
        >
          <Plus className="mr-2 h-4 w-4" />
          {formatMessage({ id: "SERVER.CREATE" })}
        </Button>
      </div>

      <div>
        <Card className="border-0 shadow-xl bg-gradient-to-br from-white to-gray-50 dark:from-gray-800 dark:to-gray-900">
          <CardHeader>
            <CardTitle className="text-xl font-bold gradient-text flex items-center gap-2">
              <ServerIcon className="h-5 w-5" />
              {formatMessage({ id: "SERVER.YOUR_INSTANCES" })}
            </CardTitle>
          </CardHeader>
          <CardContent>
            <div className="overflow-x-auto -mx-6 sm:mx-0">
              <div className="inline-block min-w-full align-middle">
                <Table>
                  <TableHeader>
                    <TableRow className="border-gray-200 dark:border-gray-700">
                      <TableHead className="font-semibold">
                        {formatMessage({ id: "SERVER.TABLE.NAME" })}
                      </TableHead>
                      <TableHead className="font-semibold">
                        {formatMessage({ id: "SERVER.TABLE.STATUS" })}
                      </TableHead>
                      <TableHead className="font-semibold hidden md:table-cell">
                        {formatMessage({ id: "SERVER.TABLE.SPECS" })}
                      </TableHead>
                      <TableHead className="font-semibold hidden lg:table-cell">
                        {formatMessage({ id: "SERVER.TABLE.IP" })}
                      </TableHead>
                      <TableHead className="font-semibold hidden sm:table-cell">
                        {formatMessage({ id: "SERVER.TABLE.VMID" })}
                      </TableHead>
                      <TableHead className="font-semibold text-right">
                        {formatMessage({ id: "SERVER.ACTIONS" })}
                      </TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {servers.length === 0 ? (
                      <TableRow>
                        <TableCell colSpan={6} className="text-center h-32">
                          <div className="flex flex-col items-center justify-center space-y-3">
                            <div className="w-16 h-16 rounded-full bg-gradient-to-br from-gray-100 to-gray-200 dark:from-gray-700 dark:to-gray-800 flex items-center justify-center">
                              <ServerIcon className="h-8 w-8 text-gray-400" />
                            </div>
                            <p className="text-muted-foreground">
                              {formatMessage({ id: "SERVER.EMPTY" })}
                            </p>
                          </div>
                        </TableCell>
                      </TableRow>
                    ) : (
                      servers.map((server) => (
                        <TableRow
                          key={server.id}
                          className="border-gray-200 dark:border-gray-700 hover:bg-gray-50 dark:hover:bg-gray-700/30 transition-colors"
                        >
                          <TableCell className="font-medium">
                            <div className="flex items-center gap-2">
                              <div className="w-2 h-2 rounded-full bg-gradient-to-br from-primary to-accent" />
                              {server.name}
                            </div>
                          </TableCell>
                          <TableCell>
                            <Badge
                              variant={server.status === "Running" ? "default" : "secondary"}
                              className={
                                server.status === "Running"
                                  ? "gradient-primary text-white shadow-md"
                                  : ""
                              }
                            >
                              {server.status}
                            </Badge>
                          </TableCell>
                          <TableCell className="hidden md:table-cell">
                            <div className="text-sm">
                              <span className="font-medium">{server.cpuCores}</span> vCPU /
                              <span className="font-medium"> {server.ram}</span> MB /
                              <span className="font-medium"> {server.diskSize}</span> GB
                            </div>
                          </TableCell>
                          <TableCell className="hidden lg:table-cell font-mono text-sm">
                            {server.ipAddress || <span className="text-muted-foreground">-</span>}
                          </TableCell>
                          <TableCell className="hidden sm:table-cell">
                            <Badge variant="outline" className="font-mono">
                              {server.proxmoxVmid}
                            </Badge>
                          </TableCell>
                          <TableCell className="text-right">
                            <div className="flex items-center justify-end gap-3">
                              {server.status === "Running" ? (
                                <>
                                  <Button
                                    variant="outline"
                                    size="sm"
                                    className="h-8 text-orange-600 hover:text-orange-700 hover:bg-orange-50 dark:border-gray-700 dark:hover:bg-orange-900/20"
                                    disabled={isStopping}
                                    onClick={() => stopServer({ pathParam: { id: server.id }, body: {} })}
                                  >
                                    <Square className="h-3.5 w-3.5 mr-1.5" />
                                    {formatMessage({ id: "SERVER.STOP" })}
                                  </Button>
                                  <Button
                                    variant="outline"
                                    size="sm"
                                    className="h-8 text-purple-600 hover:text-purple-700 hover:bg-purple-50 dark:border-gray-700 dark:hover:bg-purple-900/20"
                                    disabled={isRestarting}
                                    onClick={() => restartServer({ pathParam: { id: server.id }, body: {} })}
                                  >
                                    <RotateCw className="h-3.5 w-3.5 mr-1.5" />
                                    {formatMessage({ id: "SERVER.RESTART" })}
                                  </Button>
                                </>
                              ) : (
                                <Button
                                  variant="outline"
                                  size="sm"
                                  className="h-8 text-green-600 hover:text-green-700 hover:bg-green-50 dark:border-gray-700 dark:hover:bg-green-900/20"
                                  disabled={isStarting}
                                  onClick={() => startServer({ pathParam: { id: server.id }, body: {} })}
                                >
                                  <Play className="h-3.5 w-3.5 mr-1.5" />
                                  {formatMessage({ id: "SERVER.START" })}
                                </Button>
                              )}

                              <div className="w-px h-6 bg-gray-200 dark:bg-gray-700 mx-1" />

                              <ActionDropdown
                                formatMessage={formatMessage}
                                onEdit={() =>
                                  openModal("UpdateServer", {
                                    title: formatMessage({ id: "SERVER.UPDATE.TITLE" }),
                                    server: {
                                      id: server.id,
                                      cores: server.cpuCores,
                                      ram: server.ram,
                                      diskSize: server.diskSize
                                    }
                                  })
                                }
                                onDelete={() =>
                                  openModal("DeleteServer", {
                                    title: formatMessage({ id: "SERVER.DELETE.TITLE" }),
                                    server: {
                                      id: server.id,
                                      name: server.name
                                    }
                                  })
                                }
                                onResetPassword={() =>
                                  openModal("ResetVmPassword", {
                                    title: formatMessage({ id: "SERVER.RESET_PASSWORD.TITLE" }),
                                    server: {
                                      id: server.id,
                                      name: server.name,
                                      defaultUsername: "ubuntu"
                                    }
                                  })
                                }
                              />
                            </div>
                          </TableCell>
                        </TableRow>
                      ))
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
