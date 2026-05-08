import { useIntl } from "react-intl";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { UserPlus } from "lucide-react";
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
import { useCreate, useInvalidation } from "@/hooks/useQueryToolkit";

const createUserSchema = z
  .object({
    email: z.string().email("Invalid email address"),
    password: z
      .string()
      .min(12, "Password must be at least 12 characters")
      .regex(/[A-Z]/, "Must contain at least one uppercase letter")
      .regex(/[a-z]/, "Must contain at least one lowercase letter")
      .regex(/[0-9]/, "Must contain at least one digit")
      .regex(/[^A-Za-z0-9]/, "Must contain at least one special character"),
    confirmPassword: z.string().min(1, "Please confirm the password")
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"]
  });

type CreateUserForm = z.infer<typeof createUserSchema>;

export default function CreateUserModal() {
  const { formatMessage } = useIntl();
  const closeModal = useAppStore((s) => s.closeModal);
  const invalidation = useInvalidation();

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<CreateUserForm>({
    resolver: zodResolver(createUserSchema),
    defaultValues: { email: "", password: "", confirmPassword: "" }
  });

  const { mutate, isPending } = useCreate({
    resource: "user",
    selectMethod: "create",
    mutationOptions: {
      onSuccess: () => {
        toast.success(formatMessage({ id: "USER.CREATE.SUCCESS" }));
        invalidation.invalidateOne({ resource: "user", selectMethod: "getList" });
        reset();
        closeModal();
      },
      onError: (err: unknown) => {
        toast.error(
          (err as { message?: string })?.message ??
            formatMessage({ id: "USER.CREATE.ERROR" })
        );
      }
    }
  });

  const onSubmit = (data: CreateUserForm) => {
    mutate({ pathParam: {}, body: { email: data.email, password: data.password } });
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-2xl gradient-text flex items-center gap-2">
          <UserPlus className="h-5 w-5" />
          {formatMessage({ id: "USER.CREATE.TITLE" })}
        </DialogTitle>
        <DialogDescription className="text-muted-foreground">
          {formatMessage({ id: "USER.CREATE.DESC" })}
        </DialogDescription>
      </DialogHeader>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-5 pt-4">
        {/* Email */}
        <div className="grid gap-3">
          <Label htmlFor="create-user-email" className="text-sm font-semibold">
            {formatMessage({ id: "USER.CREATE.EMAIL" })}
          </Label>
          <Input
            id="create-user-email"
            type="email"
            autoComplete="off"
            {...register("email")}
            placeholder="user@example.com"
            className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
          />
          {errors.email && (
            <p className="text-sm text-red-500">{errors.email.message}</p>
          )}
        </div>

        {/* Password */}
        <div className="grid gap-3">
          <Label htmlFor="create-user-password" className="text-sm font-semibold">
            {formatMessage({ id: "USER.CREATE.PASSWORD" })}
          </Label>
          <Input
            id="create-user-password"
            type="password"
            autoComplete="new-password"
            {...register("password")}
            className="h-11 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-primary"
          />
          {errors.password && (
            <p className="text-sm text-red-500">{errors.password.message}</p>
          )}
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "USER.CREATE.PASSWORD_HINT" })}
          </p>
        </div>

        {/* Confirm Password */}
        <div className="grid gap-3">
          <Label htmlFor="create-user-confirm" className="text-sm font-semibold">
            {formatMessage({ id: "USER.CREATE.CONFIRM_PASSWORD" })}
          </Label>
          <Input
            id="create-user-confirm"
            type="password"
            autoComplete="new-password"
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
              ? formatMessage({ id: "USER.CREATE.SUBMITTING" })
              : formatMessage({ id: "USER.CREATE.SUBMIT" })}
          </Button>
        </DialogFooter>
      </form>
    </>
  );
}
