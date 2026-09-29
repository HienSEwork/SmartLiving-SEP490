import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { authApi } from "../data/authApi";
import { clearSession, loadSession, onSessionChangedElsewhere, refreshSession, saveSession } from "../data/sessionStore";
import { AuthError, isAccessTokenFresh, type AuthUser, type Session } from "../domain/auth";

type Status = "loading" | "authenticated" | "anonymous";

interface AuthContextValue {
  status: Status;
  user: AuthUser | null;
  login(email: string, password: string): Promise<Session>;
  logout(): Promise<void>;
  /** Adopt a session returned by the API (e.g. after changing the password). */
  applySession(session: Session): void;
  /** Returns a valid access token, refreshing it first when it is about to expire. */
  getAccessToken(): Promise<string | null>;
  /** fetch() with the bearer token; retries once after refreshing when the API answers 401. */
  authFetch(input: string, init?: RequestInit): Promise<Response>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const sessionRef = useRef<Session | null>(null);

  const adopt = useCallback((next: Session | null) => {
    sessionRef.current = next;
    setSession(next);
    setStatus(next ? "authenticated" : "anonymous");
  }, []);

  const applySession = useCallback(
    (next: Session) => {
      saveSession(next);
      adopt(next);
    },
    [adopt],
  );

  const signOutLocally = useCallback(() => {
    clearSession();
    adopt(null);
  }, [adopt]);

  const getAccessToken = useCallback(async () => {
    const current = sessionRef.current;
    if (!current) return null;
    if (isAccessTokenFresh(current)) return current.accessToken;
    try {
      const next = await refreshSession();
      adopt(next);
      return next?.accessToken ?? null;
    } catch {
      return current.accessToken; // offline: let the request fail normally
    }
  }, [adopt]);

  // Restore the session on start-up.
  useEffect(() => {
    let cancelled = false;
    const stored = loadSession();
    if (!stored) {
      adopt(null);
      return;
    }
    if (isAccessTokenFresh(stored)) {
      adopt(stored);
      return;
    }
    refreshSession()
      .then((next) => !cancelled && adopt(next))
      .catch(() => !cancelled && adopt(stored)); // offline: keep the stored session and retry later
    return () => {
      cancelled = true;
    };
  }, [adopt]);

  // Follow sign-in / refresh / sign-out performed in other tabs.
  useEffect(() => onSessionChangedElsewhere(adopt), [adopt]);

  // Refresh one minute before the access token expires.
  useEffect(() => {
    if (!session) return;
    const delay = Math.max(Date.parse(session.accessTokenExpiresAt) - Date.now() - 60_000, 5_000);
    const timer = window.setTimeout(() => {
      refreshSession().then(adopt).catch(() => undefined);
    }, delay);
    return () => window.clearTimeout(timer);
  }, [session, adopt]);

  const login = useCallback(
    async (email: string, password: string) => {
      const { data } = await authApi.login(email, password);
      applySession(data);
      return data;
    },
    [applySession],
  );

  const logout = useCallback(async () => {
    const current = sessionRef.current;
    signOutLocally();
    if (current) {
      // Best effort: the local session is already gone even if the server cannot be reached.
      await authApi.logout(current.accessToken, current.refreshToken).catch(() => undefined);
    }
  }, [signOutLocally]);

  const authFetch = useCallback(
    async (input: string, init: RequestInit = {}) => {
      const send = (token: string | null) => {
        const headers = new Headers(init.headers);
        if (token) headers.set("Authorization", `Bearer ${token}`);
        return fetch(input, { ...init, headers });
      };
      const response = await send(await getAccessToken());
      if (response.status !== 401 || !sessionRef.current) return response;

      const next = await refreshSession().catch(() => null);
      if (!next || next.accessToken === sessionRef.current?.accessToken) {
        signOutLocally();
        return response;
      }
      adopt(next);
      return send(next.accessToken);
    },
    [adopt, getAccessToken, signOutLocally],
  );

  const value = useMemo<AuthContextValue>(
    () => ({ status, user: session?.user ?? null, login, logout, applySession, getAccessToken, authFetch }),
    [status, session, login, logout, applySession, getAccessToken, authFetch],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside <AuthProvider>.");
  return context;
}

export function errorMessage(error: unknown): string {
  return error instanceof AuthError ? error.message : "An unexpected error occurred. Please try again later.";
}
