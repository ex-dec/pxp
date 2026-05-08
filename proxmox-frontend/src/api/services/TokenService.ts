import Cookies from "js-cookie";

class TokenService {
  private static readonly ACCESS_TOKEN = "accessToken";

  static setAccessToken(token: string): void {
    Cookies.set(this.ACCESS_TOKEN, token, {
      secure: window.location.protocol === "https:",
      sameSite: "strict"
    });
  }

  static getAccessToken(): string | undefined {
    return Cookies.get(this.ACCESS_TOKEN);
  }

  static getIsCookieExist(): boolean {
    return !!Cookies.get(this.ACCESS_TOKEN);
  }

  static clearAuthData(): void {
    Cookies.remove(this.ACCESS_TOKEN);
  }

  /**
   * One-time migration: move token from localStorage to cookies.
   * Safe to call on every app startup — no-op if already migrated.
   */
  static migrateFromLocalStorage(): void {
    const legacyToken = localStorage.getItem("token");
    if (legacyToken && !Cookies.get(this.ACCESS_TOKEN)) {
      Cookies.set(this.ACCESS_TOKEN, legacyToken, {
        secure: window.location.protocol === "https:",
        sameSite: "strict"
      });
      localStorage.removeItem("token");
    }
  }
}

export default TokenService;
