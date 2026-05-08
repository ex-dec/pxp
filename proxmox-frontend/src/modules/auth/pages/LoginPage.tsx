import { useNavigate } from "react-router";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { useIntl } from "react-intl";
import { motion } from "framer-motion";
import { LogIn, Mail, Lock, Sparkles } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useCreate } from "@/hooks/useQueryToolkit";
import TokenService from "@/api/services/TokenService";
import { RouteConstants } from "@/constants/RouteConstants";
import type { LoginResponse } from "@/types/auth/LoginResponse";

const loginSchema = z.object({
  email: z.string().email("Invalid email address"),
  password: z.string().min(12, "Password must be at least 12 characters")
});

type LoginForm = z.infer<typeof loginSchema>;

export default function LoginPage() {
  const { formatMessage } = useIntl();
  const navigate = useNavigate();

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<LoginForm>({
    resolver: zodResolver(loginSchema)
  });

  const { mutate, isPending } = useCreate({
    resource: "auth",
    selectMethod: "login",
    mutationOptions: {
      onSuccess: (data) => {
        const response = data as unknown as { data: LoginResponse };
        TokenService.setAccessToken(response.data.accessToken);
        toast.success(formatMessage({ id: "AUTH.LOGIN.SUCCESS" }));
        navigate(`/${RouteConstants.DASHBOARD}`);
      },
      onError: (error) => {
        toast.error((error as { message?: string })?.message ?? "Login failed");
      }
    }
  });

  const onSubmit = (data: LoginForm) => {
    mutate({ pathParam: {}, body: data });
  };

  return (
    <motion.div
      initial={{ opacity: 0, y: 20 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.5 }}
      className="w-full max-w-md"
    >
      <div className="text-center mb-8">
        <motion.div
          initial={{ scale: 0.8, opacity: 0 }}
          animate={{ scale: 1, opacity: 1 }}
          transition={{ delay: 0.2 }}
          className="inline-flex items-center justify-center w-16 h-16 rounded-2xl gradient-primary shadow-lg mb-4"
        >
          <Sparkles className="h-8 w-8 text-white" />
        </motion.div>
        <h2 className="text-3xl sm:text-4xl font-bold gradient-text">
          {formatMessage({ id: "AUTH.LOGIN.TITLE" })}
        </h2>
        <p className="mt-3 text-base text-muted-foreground">
          {formatMessage({ id: "AUTH.LOGIN.SUBTITLE" })}
        </p>
      </div>

      <div className="bg-white/80 dark:bg-gray-800/80 backdrop-blur-xl py-8 px-6 sm:px-10 shadow-2xl rounded-2xl border-0">
        <form className="space-y-5" onSubmit={handleSubmit(onSubmit)}>
          <div className="space-y-2">
            <label className="block text-sm font-semibold text-gray-700 dark:text-gray-300">
              {formatMessage({ id: "AUTH.LOGIN.EMAIL" })}
            </label>
            <div className="relative">
              <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                <Mail className="h-5 w-5 text-gray-400" />
              </div>
              <input
                {...register("email")}
                type="email"
                autoComplete="email"
                placeholder={formatMessage({ id: "AUTH.FORM.EMAIL.PLACEHOLDER" })}
                className="appearance-none block w-full pl-10 pr-3 py-3 border border-gray-300 dark:border-gray-600 rounded-xl shadow-sm placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent text-sm dark:bg-gray-700/50 dark:text-white transition-all"
              />
            </div>
            {errors.email && <p className="text-red-500 text-sm mt-1">{errors.email.message}</p>}
          </div>

          <div className="space-y-2">
            <label className="block text-sm font-semibold text-gray-700 dark:text-gray-300">
              {formatMessage({ id: "AUTH.LOGIN.PASSWORD" })}
            </label>
            <div className="relative">
              <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                <Lock className="h-5 w-5 text-gray-400" />
              </div>
              <input
                {...register("password")}
                type="password"
                autoComplete="current-password"
                placeholder={formatMessage({ id: "AUTH.FORM.PASSWORD.PLACEHOLDER" })}
                className="appearance-none block w-full pl-10 pr-3 py-3 border border-gray-300 dark:border-gray-600 rounded-xl shadow-sm placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent text-sm dark:bg-gray-700/50 dark:text-white transition-all"
              />
            </div>
            {errors.password && (
              <p className="text-red-500 text-sm mt-1">{errors.password.message}</p>
            )}
          </div>

          <div className="pt-2">
            <Button
              type="submit"
              className="w-full gradient-primary shadow-lg hover:shadow-xl transition-all duration-200 hover:scale-[1.02] h-12 text-base font-semibold"
              disabled={isSubmitting || isPending}
            >
              {isPending ? (
                <span className="flex items-center justify-center gap-2">
                  <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                  {formatMessage({ id: "AUTH.LOGIN.SUBMITTING" })}
                </span>
              ) : (
                <span className="flex items-center justify-center gap-2">
                  <LogIn className="h-5 w-5" />
                  {formatMessage({ id: "AUTH.LOGIN.SUBMIT" })}
                </span>
              )}
            </Button>
          </div>
        </form>
      </div>
    </motion.div>
  );
}
