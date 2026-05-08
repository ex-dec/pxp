import { Link, useLocation, useOutlet, useNavigate, Navigate } from "react-router";
import { LayoutDashboard, Server, Users, LogOut, Menu, Sparkles } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Sheet, SheetContent, SheetTrigger, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { useState } from "react";
import { useIntl } from "react-intl";
import ModalContainer from "@/components/modal/ModalContainer";
import TokenService from "@/api/services/TokenService";
import { RouteConstants } from "@/constants/RouteConstants";

export default function DashboardLayout() {
  if (!TokenService.getIsCookieExist()) {
    return <Navigate to={`/${RouteConstants.AUTH}/${RouteConstants.LOGIN}`} replace />;
  }

  const location = useLocation();
  const outlet = useOutlet();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);
  const { formatMessage } = useIntl();

  const handleLogout = () => {
    TokenService.clearAuthData();
    navigate(`/${RouteConstants.AUTH}/${RouteConstants.LOGIN}`);
  };

  const navItems = [
    {
      href: `/${RouteConstants.DASHBOARD}`,
      icon: LayoutDashboard,
      label: formatMessage({ id: "MENU.DASHBOARD" })
    },
    {
      href: `/${RouteConstants.SERVERS}`,
      icon: Server,
      label: formatMessage({ id: "MENU.SERVERS" })
    },
    {
      href: `/${RouteConstants.USERS}`,
      icon: Users,
      label: formatMessage({ id: "MENU.USERS" })
    }
  ];

  const NavContent = () => (
    <nav className="space-y-1.5">
      {navItems.map((item) => {
        const isActive = location.pathname === item.href;
        return (
          <div key={item.href}>
            <Link
              to={item.href}
              onClick={() => setOpen(false)}
              className={cn(
                "group relative flex items-center space-x-3 px-4 py-3 rounded-xl text-sm font-medium transition-all duration-200",
                isActive
                  ? "text-white shadow-lg shadow-primary/30"
                  : "text-gray-700 dark:text-gray-300 hover:bg-gray-100 dark:hover:bg-gray-700/50 hover:scale-[1.02]"
              )}
            >
              {isActive && (
                <div
                  className="absolute inset-0 rounded-xl gradient-primary pointer-events-none"
                  style={{ zIndex: -1 }}
                />
              )}
              <item.icon
                className={cn(
                  "h-5 w-5 transition-transform duration-200 relative z-10",
                  isActive ? "scale-110" : "group-hover:scale-110"
                )}
              />
              <span className="relative z-10">{item.label}</span>
            </Link>
          </div>
        );
      })}
      <div className="pt-6 mt-6 border-t border-gray-200 dark:border-gray-700">
        <button
          onClick={handleLogout}
          className="w-full group flex items-center space-x-3 px-4 py-3 rounded-xl text-sm font-medium text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-900/20 transition-all duration-200 hover:scale-[1.02]"
        >
          <LogOut className="h-5 w-5 transition-transform duration-200 group-hover:scale-110" />
          <span>{formatMessage({ id: "GLOBAL.BUTTON.LOGOUT" })}</span>
        </button>
      </div>
    </nav>
  );

  return (
    <div className="flex min-h-screen bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 dark:from-gray-900 dark:via-gray-900 dark:to-gray-800">
      {/* Desktop Sidebar */}
      <aside className="w-72 bg-white/80 dark:bg-gray-800/80 backdrop-blur-xl border-r border-gray-200/50 dark:border-gray-700/50 hidden lg:block shadow-xl z-20">
        <div className="h-20 flex items-center justify-center border-b border-gray-200/50 dark:border-gray-700/50 gradient-primary">
          <div className="flex items-center space-x-2">
            <Sparkles className="h-7 w-7 text-white" />
            <h1 className="text-2xl font-bold text-white tracking-tight">Proxmox</h1>
          </div>
        </div>
        <div className="p-6">
          <NavContent />
        </div>
      </aside>

      {/* Main Content */}
      <div className="flex-1 flex flex-col min-w-0">
        {/* Mobile Header */}
        <header className="lg:hidden h-16 flex items-center px-4 bg-white/90 dark:bg-gray-800/90 backdrop-blur-xl border-b border-gray-200/50 dark:border-gray-700/50 shadow-sm sticky top-0 z-50">
          <Sheet open={open} onOpenChange={setOpen}>
            <SheetTrigger asChild>
              <Button variant="ghost" size="icon" className="hover:scale-110 transition-transform">
                <Menu className="h-6 w-6" />
              </Button>
            </SheetTrigger>
            <SheetContent
              side="left"
              className="w-[85%] sm:w-[320px] bg-white/95 dark:bg-gray-800/95 backdrop-blur-xl"
            >
              <SheetHeader className="mb-8">
                <SheetTitle className="flex items-center space-x-2 text-xl">
                  <Sparkles className="h-6 w-6 text-primary" />
                  <span className="gradient-text">Proxmox Provisioner</span>
                </SheetTitle>
              </SheetHeader>
              <NavContent />
            </SheetContent>
          </Sheet>
          <div className="ml-4 flex items-center space-x-2">
            <Sparkles className="h-5 w-5 text-primary" />
            <h1 className="text-lg font-bold gradient-text">Proxmox</h1>
          </div>
        </header>

        <main className="flex-1 overflow-y-auto p-4 sm:p-6 md:p-8 lg:p-10 relative">
          {outlet}
        </main>
      </div>

      {/* Global Modal Container */}
      <ModalContainer />
    </div>
  );
}
