import { useEffect } from "react";
import { CircleAlert, CircleCheck, X } from "lucide-react";
import { t } from "../i18n/language";

/**
 * The result of an action as a full-width bar at the top of the page. It takes its own space, so it pushes the content
 * down, and it sticks under the top bar, so it is seen at once even when the user has scrolled far down.
 * A success closes by itself; an error stays until it is closed or the next action.
 */
export function AnnouncementBar({ kind, message, onClose }: { kind: "success" | "error"; message: string; onClose: () => void }) {
  useEffect(() => {
    if (!message || kind === "error") return;
    const timer = window.setTimeout(onClose, 6000);
    return () => window.clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [message, kind]);
  if (!message) return null;
  const Icon = kind === "error" ? CircleAlert : CircleCheck;
  return <div role={kind === "error" ? "alert" : "status"}
    className={`sticky top-16 z-20 flex items-center gap-3 rounded-b-xl px-4 py-3 text-sm font-semibold text-white shadow-md ${kind === "error" ? "bg-rose-600" : "bg-emerald-600"}`}>
    <Icon className="h-5 w-5 shrink-0" aria-hidden="true" />
    <span className="flex-1">{message}</span>
    <button type="button" onClick={onClose} aria-label={t("Đóng thông báo")} className="rounded-md p-1 hover:bg-white/20"><X className="h-4 w-4" aria-hidden="true" /></button>
  </div>;
}
