import { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../../auth";
import { TYPE_LABELS, type NotificationItem, type NotificationType } from "../domain/entities/notification";
import { notificationApi } from "../data/datasources/notificationApi";
import { notifyNotificationsChanged } from "./useUnreadNotificationCount";

/** How often new notifications are looked for while the tab is visible. */
const POLL_MS = 15_000;
/** A pop-up closes by itself after this long (paused while the pointer is over it). */
const SHOW_MS = 8_000;
const MAX_VISIBLE = 3;
/** Query parameter the notification centre reads to open one notification's detail. */
export const OPEN_NOTIFICATION_PARAM = "open";

const TYPE_DOT: Record<NotificationType, string> = {
  Bill: "bg-blue-500",
  Payment: "bg-sky-500",
  Maintenance: "bg-amber-500",
  Contract: "bg-purple-500",
  Announcement: "bg-emerald-500",
  System: "bg-slate-500",
};

type Popup = { item: NotificationItem; summary?: number };

/**
 * FE-19 UC-88: pops up a small card in the bottom-right corner when a new notification arrives, so the user notices it
 * without opening the bell. Notifications already unread when the portal opens are summed up in one card per session.
 */
export function NewNotificationToaster() {
  const { authFetch, user } = useAuth();
  const navigate = useNavigate();
  const [popups, setPopups] = useState<Popup[]>([]);
  const seen = useRef<Set<string> | null>(null);

  const dismiss = useCallback((id: string) => setPopups((list) => list.filter((p) => p.item.id !== id)), []);

  const check = useCallback(async () => {
    let unread: NotificationItem[];
    try {
      unread = (await notificationApi.list(authFetch, true)).data;
    } catch {
      return;     // the pop-ups are a convenience; the bell and the notification centre still work
    }
    if (seen.current === null) {
      // First look after sign-in or reload: remember what is already there, mention it once per session.
      seen.current = new Set(unread.map((n) => n.id));
      const key = `smartliving:unread-summary:${user?.id ?? ""}`;
      try {
        if (unread.length > 0 && !sessionStorage.getItem(key)) {
          sessionStorage.setItem(key, "1");
          setPopups([{ item: unread[0], summary: unread.length }]);
        }
      } catch {
        /* storage blocked: skip the summary */
      }
      return;
    }
    const fresh = unread.filter((n) => !seen.current!.has(n.id));
    if (fresh.length === 0) return;
    fresh.forEach((n) => seen.current!.add(n.id));
    setPopups((list) => [...fresh.map((item) => ({ item })), ...list].slice(0, MAX_VISIBLE));
    notifyNotificationsChanged();     // bell badge and an open notification centre refresh right away
  }, [authFetch, user?.id]);

  useEffect(() => {
    if (!user) {
      seen.current = null;
      setPopups([]);
      return;
    }
    void check();
    const timer = window.setInterval(() => document.visibilityState === "visible" && void check(), POLL_MS);
    const onVisible = () => document.visibilityState === "visible" && void check();
    document.addEventListener("visibilitychange", onVisible);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener("visibilitychange", onVisible);
    };
  }, [user, check]);

  if (popups.length === 0) return null;
  return (
    <div className="pointer-events-none fixed bottom-4 right-4 z-[80] flex w-[calc(100%-2rem)] max-w-sm flex-col gap-2" aria-live="polite">
      {popups.map((p) => (
        <PopupCard
          key={p.item.id}
          popup={p}
          onClose={() => dismiss(p.item.id)}
          onOpen={() => {
            dismiss(p.item.id);
            navigate(p.summary ? "/notifications" : `/notifications?${OPEN_NOTIFICATION_PARAM}=${encodeURIComponent(p.item.id)}`);
          }}
        />
      ))}
    </div>
  );
}

function PopupCard({ popup, onClose, onOpen }: { popup: Popup; onClose: () => void; onOpen: () => void }) {
  const { item, summary } = popup;
  const [hover, setHover] = useState(false);

  useEffect(() => {
    if (hover) return;
    const timer = window.setTimeout(onClose, SHOW_MS);
    return () => window.clearTimeout(timer);
  }, [hover, onClose]);

  return (
    <div
      role="status"
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      className="pointer-events-auto rounded-2xl border border-[#E1E9E6] border-l-4 border-l-[#18B878] bg-white p-4 shadow-xl"
    >
      <div className="flex items-start gap-3">
        <span className={`mt-1.5 h-2.5 w-2.5 shrink-0 rounded-full ${TYPE_DOT[item.type] ?? "bg-slate-500"}`} />
        <div className="min-w-0 flex-1">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[#18B878]">
            {summary ? "Thông báo chưa đọc" : `Thông báo mới · ${TYPE_LABELS[item.type] ?? item.type}`}
          </p>
          <p className="mt-0.5 truncate text-sm font-bold text-[#102A43]">
            {summary ? `Bạn có ${summary} thông báo chưa đọc` : item.title}
          </p>
          <p className="mt-0.5 line-clamp-2 text-xs text-[#60758A]">{summary ? `Mới nhất: ${item.title}` : item.content}</p>
          <div className="mt-2 flex gap-2">
            <button type="button" onClick={onOpen} className="rounded-lg bg-[#18B878] px-3 py-1 text-[11px] font-bold text-white hover:bg-[#15a26a]">
              {summary ? "Xem tất cả" : "Xem"}
            </button>
            <button type="button" onClick={onClose} className="rounded-lg px-3 py-1 text-[11px] font-bold text-[#60758A] hover:bg-[#F4F8F6]">
              Để sau
            </button>
          </div>
        </div>
        <button type="button" onClick={onClose} aria-label="Đóng" className="text-lg leading-none text-[#8C9BA8] hover:text-[#102A43]">
          ×
        </button>
      </div>
    </div>
  );
}
