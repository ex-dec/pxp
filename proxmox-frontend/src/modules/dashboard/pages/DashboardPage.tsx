import { useIntl } from "react-intl";
import { Server, Cpu, HardDrive, Activity, TrendingUp } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { useOne } from "@/hooks/useQueryToolkit";
import TokenService from "@/api/services/TokenService";
import type { ServerResponse } from "@/types/server/ServerResponse";

export default function DashboardPage() {
  const { formatMessage } = useIntl();

  const { data } = useOne({
    resource: "server",
    selectMethod: "getList",
    params: { pathParam: {}, body: {} },
    queryOptions: { enabled: TokenService.getIsCookieExist() }
  });

  const servers = (data as unknown as { data: ServerResponse[] } | undefined)?.data ?? [];

  const stats = {
    totalServers: servers.length,
    running: servers.filter((s) => s.status === "Running").length,
    totalRam: servers.reduce((acc, s) => acc + s.ram, 0),
    totalDisk: servers.reduce((acc, s) => acc + s.diskSize, 0)
  };

  const statCards = [
    {
      title: formatMessage({ id: "DASHBOARD.STAT.TOTAL_SERVERS" }),
      value: stats.totalServers,
      icon: Server,
      gradient: "from-blue-500 to-cyan-500",
      bgGradient: "from-blue-500/10 to-cyan-500/10",
      subtitle: formatMessage({ id: "DASHBOARD.STAT.TOTAL_SERVERS_SUB" })
    },
    {
      title: formatMessage({ id: "DASHBOARD.STAT.ACTIVE_SERVERS" }),
      value: stats.running,
      icon: Activity,
      gradient: "from-green-500 to-emerald-500",
      bgGradient: "from-green-500/10 to-emerald-500/10",
      subtitle: formatMessage({ id: "DASHBOARD.STAT.ACTIVE_SERVERS_SUB" })
    },
    {
      title: formatMessage({ id: "DASHBOARD.STAT.TOTAL_RAM" }),
      value: `${stats.totalRam} MB`,
      icon: Cpu,
      gradient: "from-purple-500 to-pink-500",
      bgGradient: "from-purple-500/10 to-pink-500/10",
      subtitle: formatMessage({ id: "DASHBOARD.STAT.TOTAL_RAM_SUB" })
    },
    {
      title: formatMessage({ id: "DASHBOARD.STAT.STORAGE" }),
      value: `${stats.totalDisk} GB`,
      icon: HardDrive,
      gradient: "from-orange-500 to-red-500",
      bgGradient: "from-orange-500/10 to-red-500/10",
      subtitle: formatMessage({ id: "DASHBOARD.STAT.STORAGE_SUB" })
    }
  ];

  return (
    <div className="space-y-8">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h2 className="text-3xl sm:text-4xl font-bold tracking-tight gradient-text">
            {formatMessage({ id: "DASHBOARD.TITLE" })}
          </h2>
          <p className="text-muted-foreground mt-1">
            {formatMessage({ id: "DASHBOARD.SUBTITLE" })}
          </p>
        </div>
        <div className="flex items-center space-x-2 text-sm text-green-600 dark:text-green-400 bg-green-50 dark:bg-green-900/20 px-4 py-2 rounded-full w-fit">
          <TrendingUp className="h-4 w-4" />
          <span className="font-medium">{formatMessage({ id: "DASHBOARD.STATUS" })}</span>
        </div>
      </div>

      <div className="grid gap-4 sm:gap-6 grid-cols-1 sm:grid-cols-2 lg:grid-cols-4">
        {statCards.map((stat) => (
          <div key={stat.title}>
            <Card className="card-hover border-0 shadow-lg bg-gradient-to-br from-white to-gray-50 dark:from-gray-800 dark:to-gray-900 overflow-hidden group">
              <div
                className={`absolute inset-0 bg-gradient-to-br ${stat.bgGradient} opacity-0 group-hover:opacity-100 transition-opacity duration-300`}
              />
              <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-3 relative z-10">
                <CardTitle className="text-sm font-semibold text-gray-700 dark:text-gray-300">
                  {stat.title}
                </CardTitle>
                <div className={`p-2.5 rounded-xl bg-gradient-to-br ${stat.gradient} shadow-lg`}>
                  <stat.icon className="h-5 w-5 text-white" />
                </div>
              </CardHeader>
              <CardContent className="relative z-10">
                <div className="text-3xl font-bold text-gray-900 dark:text-white mb-1">
                  {stat.value}
                </div>
                <p className="text-xs text-muted-foreground flex items-center">{stat.subtitle}</p>
              </CardContent>
            </Card>
          </div>
        ))}
      </div>

      <div className="grid gap-4 sm:gap-6 grid-cols-1 lg:grid-cols-7">
        <div className="lg:col-span-4">
          <Card className="border-0 shadow-xl bg-gradient-to-br from-white to-gray-50 dark:from-gray-800 dark:to-gray-900">
            <CardHeader>
              <CardTitle className="text-xl font-bold gradient-text">
                {formatMessage({ id: "DASHBOARD.OVERVIEW" })}
              </CardTitle>
            </CardHeader>
            <CardContent className="pl-2">
              <div className="h-[300px] sm:h-[350px] flex items-center justify-center">
                <div className="text-center space-y-4">
                  <div className="w-20 h-20 mx-auto rounded-full bg-gradient-to-br from-primary to-accent flex items-center justify-center shadow-lg">
                    <TrendingUp className="h-10 w-10 text-white" />
                  </div>
                  <p className="text-muted-foreground text-sm sm:text-base">
                    {formatMessage({ id: "DASHBOARD.CHART_PLACEHOLDER" })}
                  </p>
                  <p className="text-xs text-muted-foreground max-w-xs mx-auto">
                    {formatMessage({ id: "DASHBOARD.CHART_DESC" })}
                  </p>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="lg:col-span-3">
          <Card className="border-0 shadow-xl bg-gradient-to-br from-white to-gray-50 dark:from-gray-800 dark:to-gray-900 h-full">
            <CardHeader>
              <CardTitle className="text-xl font-bold gradient-text">
                {formatMessage({ id: "DASHBOARD.QUICK_STATS" })}
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-3">
                {[
                  { key: "DASHBOARD.QUICK.UPTIME", value: "99.9%", color: "blue" },
                  { key: "DASHBOARD.QUICK.CPU", value: "45%", color: "green" },
                  { key: "DASHBOARD.QUICK.MEMORY", value: "62%", color: "purple" },
                  { key: "DASHBOARD.QUICK.NETWORK", value: "1.2 GB/s", color: "orange" }
                ].map((item) => (
                  <div
                    key={item.key}
                    className={`flex items-center justify-between p-3 rounded-lg bg-${item.color}-50 dark:bg-${item.color}-900/20`}
                  >
                    <span className="text-sm font-medium text-gray-700 dark:text-gray-300">
                      {formatMessage({ id: item.key })}
                    </span>
                    <span
                      className={`text-sm font-bold text-${item.color}-600 dark:text-${item.color}-400`}
                    >
                      {item.value}
                    </span>
                  </div>
                ))}
              </div>
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  );
}
