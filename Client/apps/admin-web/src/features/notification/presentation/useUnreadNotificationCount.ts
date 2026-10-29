import { useCallback, useEffect, useState } from "react";
import { useAuth } from "../../auth";
import { notificationApi } from "../data/datasources/notificationApi";

/** Fired after the user reads notifications so every unread badge refreshes at once. */
export const NOTIFICATIONS_CHANGED_EVENT = "smartliving:notifications-changed";
const CHANGED_EVENT = NOTIFICATIONS_CHANGED_EVENT;
const POLL_MS = 60_000;

export function notifyNotificationsChanged(): void {
  window.dispatchEvent(new Event(CHANGED_EVENT));
}

/**
 * Unread notification count of the signed-in user (UC-88 bell badge). Refreshes on mount, when notifications are
 * read on this page, when the browser tab regains focus and every minute. Stays 0 when the API cannot be reached.
 */
export function useUnreadNotificationCount(): number {
  const { authFetch, user } = useAuth();
  const [count, setCount] = useState(0);

  const refresh = useCallback(async () => {
    try {
      setCount((await notificationApi.unreadCount(authFetch)).data.unreadCount);
    } catch {
      /* keep the last known value: a badge must never break the layout */
    }
  }, [authFetch]);

  useEffect(() => {
    if (!user) {
      setCount(0);
      return;
    }
    void refresh();
    const onChanged = () => void refresh();
    const onVisible = () => document.visibilityState === "visible" && void refresh();
    const timer = window.setInterval(onChanged, POLL_MS);
    window.addEventListener(CHANGED_EVENT, onChanged);
    document.addEventListener("visibilitychange", onVisible);
    return () => {
      window.clearInterval(timer);
      window.removeEventListener(CHANGED_EVENT, onChanged);
      document.removeEventListener("visibilitychange", onVisible);
    };
  }, [user, refresh]);

  return count;
}
