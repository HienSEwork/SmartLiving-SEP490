// FE-01 Authentication — persisted session shared by every tab of the portal.
//
// The refresh token rotates on every use and the server treats reuse of an old token as theft, so
// refreshing is serialised across tabs with the Web Locks API and the newest session is always re-read
// from storage before a refresh is attempted.

import { authApi } from "./authApi";
import { AuthError, isAccessTokenFresh, isSessionUsable, type Session } from "../domain/auth";

const KEY = "smartliving.session";
const LOCK = "smartliving.session.refresh";

export function loadSession(): Session | null {
  try {
    const raw = window.localStorage.getItem(KEY);
    const session = raw ? (JSON.parse(raw) as Session) : null;
    return isSessionUsable(session) ? session : null;
  } catch {
    return null;
  }
}

export function saveSession(session: Session): void {
  try {
    window.localStorage.setItem(KEY, JSON.stringify(session));
  } catch {
    /* storage unavailable (private mode): the session lives in memory only */
  }
}

export function clearSession(): void {
  try {
    window.localStorage.removeItem(KEY);
  } catch {
    /* ignore */
  }
}

/** Calls `listener` when another tab signs in, refreshes or signs out. */
export function onSessionChangedElsewhere(listener: (session: Session | null) => void): () => void {
  const handler = (event: StorageEvent) => {
    if (event.key === KEY) listener(loadSession());
  };
  window.addEventListener("storage", handler);
  return () => window.removeEventListener("storage", handler);
}

let inFlight: Promise<Session | null> | null = null;

/**
 * Returns a session with a fresh access token, refreshing it if needed.
 * Resolves to null when the session is gone or the server rejected the refresh token.
 */
export function refreshSession(): Promise<Session | null> {
  inFlight ??= withLock(async () => {
    const current = loadSession();
    if (!current) return null;
    if (isAccessTokenFresh(current)) return current; // another tab already refreshed
    try {
      const { data } = await authApi.refresh(current.refreshToken);
      saveSession(data);
      return data;
    } catch (error) {
      if (error instanceof AuthError && error.status === 401) {
        clearSession();
        return null;
      }
      throw error; // network problem: keep the stored session and let the caller retry later
    }
  }).finally(() => {
    inFlight = null;
  });
  return inFlight;
}

async function withLock<T>(task: () => Promise<T>): Promise<T> {
  const locks = (navigator as Navigator & { locks?: LockManager }).locks;
  return locks ? locks.request(LOCK, task) : task();
}
