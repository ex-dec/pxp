import { useIntl } from "react-intl";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { KeyRound } from "lucide-react";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import {
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { useAppStore } from "@/stores/AppStore";
import { useCreate } from "@/hooks/useQueryToolkit";

const resetPasswordSchema = z
  .object({
    username: z.string().min(1, "Username is required"),
    newPassword: z.string().min(8, "Password must be at least 8 characters"),
    confirmPassword: z.string().min(1, "Please confirm your password")
  })
  .refine((data) => data.newPassword === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"]
  });

type ResetPasswordForm = z.infer<typeof resetPasswordSchema>;

export default function ResetVmPasswordModal() {
  const { formatMessage } = useIntl();
  const closeModal = useAppStore((s) => s.closeModal);
  const modal = useAppStore((s) => s.modal);

  const props = modal.props as {
    server: { id: string; name: string; defaultUsername?: string };
  };

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<ResetPasswordForm>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: {
      username: props?.server?.defaultUsername ?? "ubuntu",
      newPassword: "",
      confirmPassword: ""
    }
  });

  const { mutate, isPending } = useCreate({
    resource: "server",
    selectMethod: "resetPassword",
    mutationOptions: {
      onSuccess: () => {
        toast.success(formatMessage({ id: "SERVER.RESET_PASSWORD.SUCCESS" }));
        reset();
        closeModal();
      },
      onError: (err: unknown) => {
        toast.error(
          (err as { message?: string })?.message ??
            formatMessage({ id: "SERVER.RESET_PASSWORD.ERROR" })
        );
      }
    }
  });

  const onSubmit = (data: ResetPasswordForm) => {
    mutate({
      pathParam: { id: props.server.id },
      body: { username: data.username, newPassword: data.newPassword }
    });
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-2xl gradient-text flex items-center gap-2">
          <KeyRound className="h-5 w-5" />
          {formatMessage({ id: "SERVER.RESET_PASSWORD.TITLE" })}
        </DialogTitle>
        <DialogDescription className="text-muted-foreground">
          {formatMessage(
            { id: "SERVER.RESET_PASSWORD.DESC" },
            { name: <strong>{props?.server?.name}</strong> }
          )}
        </DialogDescription>
      </DialogHeader>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-5 pt-4">
        {/* Username */}
        <div className="grid gap-3">
          <Label htmlFor="username" className="text-sm font-semibold">
            {formatMessage({ id: "SERVER.RESET_PASSWORD.USERNAME" })}
          </Label>
          <Input
            id="username"
            {...register("username")}
            className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
          />
          {errors.username && (
            <p className="text-sm text-red-500">{errors.username.message}</p>
          )}
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "SERVER.RESET_PASSWORD.USERNAME_HINT" })}
          </p>
        </div>

        {/* New Password */}
        <div className="grid gap-3">
          <Label htmlFor="newPassword" className="text-sm font-semibold">
            {formatMessage({ id: "SERVER.RESET_PASSWORD.NEW_PASSWORD" })}
          </Label>
          <Input
            id="newPassword"
            type="password"
            {...register("newPassword")}
            className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
          />
          {errors.newPassword && (
            <p className="text-sm text-red-500">{errors.newPassword.message}</p>
          )}
        </div>

        {/* Confirm Password */}
        <div className="grid gap-3">
          <Label htmlFor="confirmPassword" className="text-sm font-semibold">
            {formatMessage({ id: "SERVER.RESET_PASSWORD.CONFIRM_PASSWORD" })}
          </Label>
          <Input
            id="confirmPassword"
            type="password"
            {...register("confirmPassword")}
            className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
          />
          {errors.confirmPassword && (
            <p className="text-sm text-red-500">{errors.confirmPassword.message}</p>
          )}
        </div>

        <DialogFooter className="pt-4">
          <Button type="button" variant="outline" onClick={closeModal}>
            {formatMessage({ id: "GLOBAL.BUTTON.CANCEL" })}
          </Button>
          <Button
            type="submit"
            disabled={isSubmitting || isPending}
            className="gradient-primary shadow-lg hover:shadow-xl transition-all duration-200"
          >
            {isPending
              ? formatMessage({ id: "SERVER.RESET_PASSWORD.SUBMITTING" })
              : formatMessage({ id: "SERVER.RESET_PASSWORD.SUBMIT" })}
          </Button>
        </DialogFooter>
      </form>
    </>
  );
}
