// FE-01 Authentication — session of this tab, and the sign-in state shared by every tab of the portal.
//
// Where secrets live:
//   - refresh token: an HttpOnly cookie set by the API, unreadable from JavaScript (an XSS cannot steal the session);
//   - access token: memory of this tab only (30 minutes, never written to storage);
//   - localStorage: only a non-secret marker (expiry of the sign-in) so other tabs follow sign-in and sign-out.
//
// The refresh token rotates on every use and the server treats reuse of an old one as theft, so refreshing is
// serialised across tabs with the Web Locks API: the next tab's request then carries the newest cookie.

import { authApi } from "./authApi";
import { AuthError, isAccessTokenFresh, type Session } from "../domain/auth";

const KEY = "smartliving.auth";
const LOCK = "smartliving.session.refresh";
/** Earlier versions stored the whole session, refresh token included, here. */
const LEGACY_KEY = "smartliving.session";

interface Marker {
  refreshTokenExpiresAt: string;
}

let current: Session | null = null;

function storage(): Storage | null {
  try {
    return window.localStorage;
  } catch {
    return null; // storage unavailable (private mode): this tab still works on its own
  }
}

storage()?.removeItem(LEGACY_KEY);

function readMarker(): Marker | null {
  try {
    const raw = storage()?.getItem(KEY);
    const marker = raw ? (JSON.parse(raw) as Marker) : null;
    return marker && Date.parse(marker.refreshTokenExpiresAt) > Date.now() ? marker : null;
  } catch {
    return null;
  }
}

/** The session of this tab (access token included), or null. */
export function loadSession(): Session | null {
  return current;
}

/** True when some tab signed in and the refresh cookie should still be valid: worth trying a refresh. */
export function hasStoredSession(): boolean {
  return readMarker() !== null;
}

export function saveSession(session: Session): void {
  current = session;
  try {
    storage()?.setItem(KEY, JSON.stringify({ refreshTokenExpiresAt: session.refreshTokenExpiresAt } satisfies Marker));
  } catch {
    /* ignore */
  }
}

export function clearSession(): void {
  current = null;
  try {
    storage()?.removeItem(KEY);
  } catch {
    /* ignore */
  }
}

/** Calls `listener(true)` when another tab signs in or refreshes, `listener(false)` when it signs out. */
export function onSessionChangedElsewhere(listener: (signedIn: boolean) => void): () => void {
  const handler = (event: StorageEvent) => {
    if (event.key !== KEY) return;
    const signedIn = readMarker() !== null;
    if (!signedIn) current = null;
    listener(signedIn);
  };
  window.addEventListener("storage", handler);
  return () => window.removeEventListener("storage", handler);
}

let inFlight: Promise<Session | null> | null = null;

/**
 * Returns a session with a fresh access token, asking the API for one (with the refresh cookie) if needed.
 * Resolves to null when the user is signed out or the server rejected the refresh cookie.
 */
export function refreshSession(): Promise<Session | null> {
  inFlight ??= withLock(async () => {
    if (current && isAccessTokenFresh(current)) return current; // refreshed while waiting for the lock
    if (!hasStoredSession()) {
      current = null;
      return null;
    }
    try {
      const { data } = await authApi.refresh();
      saveSession(data);
      return data;
    } catch (error) {
      if (error instanceof AuthError && error.status === 401) {
        clearSession();
        return null;
      }
      throw error; // network problem: keep the sign-in and let the caller retry later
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
