import { useIntl } from "react-intl";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import {
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { useAppStore } from "@/stores/AppStore";
import { useDelete, useInvalidation } from "@/hooks/useQueryToolkit";
import type { ModalMap } from "@/components/modal/ModalType";

export default function DeleteServerModal() {
  const { formatMessage } = useIntl();
  const { modal, closeModal } = useAppStore();
  const invalidation = useInvalidation();

  const props = modal.props as ModalMap["DeleteServer"];
  const server = props?.server;

  const { mutate, isPending } = useDelete({
    resource: "server",
    selectMethod: "delete",
    mutationOptions: {
      onSuccess: () => {
        toast.success(formatMessage({ id: "SERVER.DELETE.SUCCESS" }));
        invalidation.invalidateOne({ resource: "server", selectMethod: "getList" });
        closeModal();
      },
      onError: (err) => {
        toast.error(
          (err as { message?: string })?.message ?? formatMessage({ id: "SERVER.DELETE.ERROR" })
        );
      }
    }
  });

  const handleDelete = () => {
    if (!server) return;
    mutate({ pathParam: { id: server.id }, body: {} });
  };

  if (!server) return null;

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-2xl text-red-600 dark:text-red-500">
          {formatMessage({ id: "SERVER.DELETE.TITLE" })}
        </DialogTitle>
        <DialogDescription className="text-base mt-2">
          {formatMessage({ id: "SERVER.DELETE.DESC" })}
          <div className="mt-4 p-3 bg-red-50 dark:bg-red-900/20 border border-red-200 dark:border-red-800 rounded-lg text-red-800 dark:text-red-300 font-medium">
            {server.name}
          </div>
        </DialogDescription>
      </DialogHeader>

      <DialogFooter className="pt-6">
        <Button type="button" variant="outline" onClick={closeModal}>
          {formatMessage({ id: "GLOBAL.BUTTON.CANCEL" })}
        </Button>
        <Button
          type="button"
          variant="destructive"
          onClick={handleDelete}
          disabled={isPending}
          className="shadow-lg hover:shadow-xl transition-all duration-200"
        >
          {isPending
            ? formatMessage({ id: "SERVER.DELETE.SUBMITTING" })
            : formatMessage({ id: "SERVER.DELETE.CONFIRM" })}
        </Button>
      </DialogFooter>
    </>
  );
}
