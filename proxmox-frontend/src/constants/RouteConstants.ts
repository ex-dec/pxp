export class RouteConstants {
  // Auth
  static readonly AUTH = "auth";
  static readonly LOGIN = "login";

  // App
  static readonly DASHBOARD = "dashboard";
  static readonly SERVERS = "servers";
  static readonly USERS = "users";

  // Computed
  static readonly AUTH_LOGIN = `${RouteConstants.AUTH}/${RouteConstants.LOGIN}`;
}
