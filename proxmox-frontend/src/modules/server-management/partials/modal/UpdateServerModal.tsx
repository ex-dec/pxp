import { useIntl } from "react-intl";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Label } from "@/components/ui/label";
import { useAppStore } from "@/stores/AppStore";
import { useUpdate, useCreate, useInvalidation } from "@/hooks/useQueryToolkit";
import type { ModalMap } from "@/components/modal/ModalType";

const updateServerSchema = z.object({
  cores: z.number().min(1).max(8),
  ram: z.number().min(512),
  disk: z.number().min(5)
});

type UpdateServerForm = z.infer<typeof updateServerSchema>;

export default function UpdateServerModal() {
  const { formatMessage } = useIntl();
  const { modal, closeModal } = useAppStore();
  const invalidation = useInvalidation();

  const props = modal.props as ModalMap["UpdateServer"];
  const server = props?.server;

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<UpdateServerForm>({
    resolver: zodResolver(updateServerSchema),
    defaultValues: {
      cores: server?.cores || 2,
      ram: server?.ram || 2048,
      disk: server?.diskSize || 20
    }
  });

  const { mutate: restartServer } = useCreate({
    resource: "server",
    selectMethod: "restart",
    mutationOptions: {
      onSuccess: () => {
        toast.success(formatMessage({ id: "SERVER.RESTART.SUCCESS" }));
        invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
      },
      onError: (err) => {
        toast.error(
          (err as { message?: string })?.message ?? formatMessage({ id: "SERVER.RESTART.ERROR" })
        );
      }
    }
  });

  const { mutate, isPending } = useUpdate({
    resource: "server",
    selectMethod: "update",
    mutationOptions: {
      onSuccess: () => {
        toast.success(formatMessage({ id: "SERVER.UPDATE.RESTART_PROMPT" }), {
          action: {
            label: formatMessage({ id: "SERVER.UPDATE.RESTART_NOW" }),
            onClick: () => {
              if (server) restartServer({ pathParam: { id: server.id }, body: {} });
            }
          },
          duration: 10000 // Beri waktu lebih lama bagi user untuk klik
        });
        invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
        closeModal();
      },
      onError: (err) => {
        toast.error(
          (err as { message?: string })?.message ?? formatMessage({ id: "SERVER.UPDATE.ERROR" })
        );
      }
    }
  });

  const onSubmit = (data: UpdateServerForm) => {
    if (!server) return;
    mutate({ pathParam: { id: server.id }, body: data });
  };

  if (!server) return null;

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-2xl gradient-text">
          {formatMessage({ id: "SERVER.UPDATE.TITLE" })}
        </DialogTitle>
        <DialogDescription className="text-base">
          {formatMessage({ id: "SERVER.UPDATE.DESC" })}
        </DialogDescription>
      </DialogHeader>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-5 py-4">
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
            {errors.cores && <p className="text-sm text-red-500">{errors.cores.message}</p>}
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
            {errors.ram && <p className="text-sm text-red-500">{errors.ram.message}</p>}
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
            {errors.disk && <p className="text-sm text-red-500">{errors.disk.message}</p>}
          </div>
        </div>

        <DialogFooter className="pt-4">
          <Button type="button" variant="outline" onClick={closeModal}>
            {formatMessage({ id: "GLOBAL.BUTTON.CANCEL" })}
          </Button>
          <Button
            type="submit"
            disabled={isSubmitting || isPending}
            className="gradient-primary shadow-lg hover:shadow-xl transition-all duration-200 w-full sm:w-auto"
          >
            {isPending
              ? formatMessage({ id: "SERVER.UPDATE.SUBMITTING" })
              : formatMessage({ id: "SERVER.UPDATE" })}
          </Button>
        </DialogFooter>
      </form>
    </>
  );
}
