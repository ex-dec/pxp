interface AppConfig {
  VITE_BACKEND_BASE_URL: string;
}

declare global {
  interface Window {
    __APP_CONFIG__?: AppConfig;
  }
}

// Runtime config takes precedence over build-time env (allows config injection at deploy time)
const runtimeConfig = window.__APP_CONFIG__;

export const appConfig: AppConfig = {
  VITE_BACKEND_BASE_URL:
    runtimeConfig?.VITE_BACKEND_BASE_URL || import.meta.env.VITE_BACKEND_BASE_URL || ""
};
