import { createPortal } from "react-dom";
import { TOAST_SLOT_ID } from "../../../shared/ui/Toaster";
import { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../../auth";
import { TYPE_LABELS, type NotificationItem, type NotificationType } from "../domain/entities/notification";
import { notificationApi } from "../data/datasources/notificationApi";
import { notifyNotificationsChanged } from "./useUnreadNotificationCount";
import { t } from "../../../shared/i18n/language";

const POLL_MS = 15_000;
const SHOW_MS = 8_000;
const MAX_VISIBLE = 3;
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
      return;
    }
    if (seen.current === null) {
      seen.current = new Set(unread.map((n) => n.id));
      const key = `smartliving:unread-summary:${user?.id ?? ""}`;
      try {
        if (unread.length > 0 && !sessionStorage.getItem(key)) {
          sessionStorage.setItem(key, "1");
          setPopups([{ item: unread[0], summary: unread.length }]);
        }
      } catch {
      }
      return;
    }
    const fresh = unread.filter((n) => !seen.current!.has(n.id));
    if (fresh.length === 0) return;
    fresh.forEach((n) => seen.current!.add(n.id));
    setPopups((list) => [...fresh.map((item) => ({ item })), ...list].slice(0, MAX_VISIBLE));
    notifyNotificationsChanged();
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
  const slot = popups.length > 0 ? document.getElementById(TOAST_SLOT_ID) : null;
  if (!slot) return null;
  return createPortal(
    <div className="flex w-full flex-col gap-2" aria-live="polite">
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
    </div>,
    slot,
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
      className="pointer-events-auto rounded-2xl border border-slate-200 border-l-4 border-l-blue-600 bg-white p-4 shadow-xl"
    >
      <div className="flex items-start gap-3">
        <span className={`mt-1.5 h-2.5 w-2.5 shrink-0 rounded-full ${TYPE_DOT[item.type] ?? "bg-slate-500"}`} />
        <div className="min-w-0 flex-1">
          <p className="text-xs font-semibold text-blue-700">
            {summary ? t("Thông báo chưa đọc") : t("Thông báo mới · {0}", TYPE_LABELS[item.type] ?? item.type)}
          </p>
          <p className="mt-0.5 truncate text-sm font-bold text-slate-900">
            {summary ? t("Bạn có {0} thông báo chưa đọc", summary) : item.title}
          </p>
          <p className="mt-0.5 line-clamp-2 text-xs text-slate-500">{summary ? t("Mới nhất: {0}", item.title) : item.content}</p>
          <div className="mt-2 flex gap-2">
            <button type="button" onClick={onOpen} className="rounded-lg bg-blue-600 px-3 py-1 text-[11px] font-semibold text-white hover:bg-blue-700">
              {summary ? t("Xem tất cả") : "Xem"}
            </button>
            <button type="button" onClick={onClose} className="rounded-lg px-3 py-1 text-[11px] font-bold text-slate-500 hover:bg-slate-50">
              {t("Để sau")}
            </button>
          </div>
        </div>
        <button type="button" onClick={onClose} aria-label={t("Đóng")} className="text-lg leading-none text-slate-400 hover:text-slate-900">
          ×
        </button>
      </div>
    </div>
  );
}
