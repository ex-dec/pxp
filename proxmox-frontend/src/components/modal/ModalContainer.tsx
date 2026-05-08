import { lazy, Suspense } from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { useAppStore } from "@/stores/AppStore";

// Lazy-loaded modal components
const CreateUserModal = lazy(
  () => import("@/modules/user-management/partials/modal/CreateUserModal")
);
const CreateServerModal = lazy(
  () => import("@/modules/server-management/partials/modal/CreateServerModal")
);
const UpdateServerModal = lazy(
  () => import("@/modules/server-management/partials/modal/UpdateServerModal")
);
const DeleteServerModal = lazy(
  () => import("@/modules/server-management/partials/modal/DeleteServerModal")
);
const ResetVmPasswordModal = lazy(
  () => import("@/modules/server-management/partials/modal/ResetVmPasswordModal")
);

export default function ModalContainer() {
  const { modal, closeModal } = useAppStore();

  if (!modal.open || !modal.modal) return null;

  const renderModal = () => {
    switch (modal.modal) {
      case "CreateUser":
        return (
          <Suspense fallback={null}>
            <CreateUserModal />
          </Suspense>
        );
      case "CreateServer":
        return (
          <Suspense fallback={null}>
            <CreateServerModal />
          </Suspense>
        );
      case "UpdateServer":
        return (
          <Suspense fallback={null}>
            <UpdateServerModal />
          </Suspense>
        );
      case "DeleteServer":
        return (
          <Suspense fallback={null}>
            <DeleteServerModal />
          </Suspense>
        );
      case "ResetVmPassword":
        return (
          <Suspense fallback={null}>
            <ResetVmPasswordModal />
          </Suspense>
        );
      default:
        return null;
    }
  };

  const props = modal.props as { title?: string } | null;

  return (
    <Dialog open={modal.open} onOpenChange={() => closeModal()}>
      <DialogContent className="sm:max-w-[500px] bg-white/95 dark:bg-gray-800/95 backdrop-blur-xl border-0 shadow-2xl">
        {props?.title && (
          <DialogHeader>
            <DialogTitle className="text-2xl gradient-text">{props.title}</DialogTitle>
          </DialogHeader>
        )}
        {renderModal()}
      </DialogContent>
    </Dialog>
  );
}
