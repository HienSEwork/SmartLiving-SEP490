import { useEffect, useSyncExternalStore } from "react";
import { createPortal } from "react-dom";
import { AlertCircle, AlertTriangle, CheckCircle2, Info, X } from "lucide-react";
import { t } from "../i18n/language";

/**
 * One place for operation messages (created, updated, deleted, failed...): a popup that slides in at the top right of
 * every page and leaves by itself. Call `toast.success(text)` / `toast.error(text)` from anywhere; `<Toaster />` is
 * mounted once in main.tsx. Field errors stay next to their field.
 */
export type ToastKind = "success" | "error" | "warning" | "info";

interface ToastItem {
  id: number;
  kind: ToastKind;
  text: string;
  leaving: boolean;
}

const SHOW_MS: Record<ToastKind, number> = { success: 4000, info: 4500, warning: 6500, error: 7000 };
const LEAVE_MS = 250;
const MAX_VISIBLE = 4;

let items: ToastItem[] = [];
let nextId = 1;
const listeners = new Set<() => void>();
const timers = new Map<number, number>();

const emit = () => listeners.forEach((listener) => listener());
const subscribe = (listener: () => void) => {
  listeners.add(listener);
  return () => listeners.delete(listener);
};
const snapshot = () => items;

function dismiss(id: number) {
  window.clearTimeout(timers.get(id));
  timers.delete(id);
  if (!items.some((x) => x.id === id && !x.leaving)) return;
  items = items.map((x) => (x.id === id ? { ...x, leaving: true } : x));
  emit();
  window.setTimeout(() => {
    items = items.filter((x) => x.id !== id);
    emit();
  }, LEAVE_MS);
}

function schedule(id: number, kind: ToastKind) {
  window.clearTimeout(timers.get(id));
  timers.set(id, window.setTimeout(() => dismiss(id), SHOW_MS[kind]));
}

/** Shows a message; the same text shown again restarts its timer instead of stacking a copy. */
export function notify(kind: ToastKind, text: string | null | undefined) {
  const message = text?.trim();
  if (!message) return;
  const same = items.find((x) => x.text === message && x.kind === kind && !x.leaving);
  if (same) {
    schedule(same.id, kind);
    return;
  }
  const id = nextId++;
  items = [...items, { id, kind, text: message, leaving: false }];
  items.filter((x) => !x.leaving).slice(0, -MAX_VISIBLE).forEach((x) => dismiss(x.id));
  emit();
  schedule(id, kind);
}

export const toast = {
  success: (text: string | null | undefined) => notify("success", text),
  error: (text: string | null | undefined) => notify("error", text),
  warning: (text: string | null | undefined) => notify("warning", text),
  info: (text: string | null | undefined) => notify("info", text),
};

/**
 * Sends an existing message state to the toaster and clears it, for screens that keep a `message` in state.
 * `useToastMessage(notice, () => setNotice(null))`.
 */
export function useToastMessage(message: { kind?: string; type?: string; text: string } | string | null | undefined, clear: () => void) {
  const kind = typeof message === "string" || !message ? "success" : (message.kind ?? message.type ?? "success");
  const text = typeof message === "string" ? message : message?.text;
  useEffect(() => {
    if (!text) return;
    notify(kind === "error" || kind === "warning" || kind === "info" ? kind : "success", text);
    clear();
    // The message itself is the trigger; `clear` is a fresh closure on every render.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [text, kind]);
}

/** A failed operation: shown as a popup instead of a banner inside the form. Renders nothing. */
export function ErrorToast({ message }: { message: string | null | undefined }) {
  useEffect(() => {
    if (message) notify("error", message);
  }, [message]);
  return null;
}

const STYLE: Record<ToastKind, { box: string; icon: string; Icon: typeof Info }> = {
  success: { box: "border-emerald-200", icon: "text-emerald-600 bg-emerald-50", Icon: CheckCircle2 },
  error: { box: "border-rose-200", icon: "text-rose-600 bg-rose-50", Icon: AlertCircle },
  warning: { box: "border-amber-200", icon: "text-amber-600 bg-amber-50", Icon: AlertTriangle },
  info: { box: "border-blue-200", icon: "text-blue-600 bg-blue-50", Icon: Info },
};
const BAR: Record<ToastKind, string> = { success: "bg-emerald-500", error: "bg-rose-500", warning: "bg-amber-500", info: "bg-blue-500" };

/** Other popups of the same corner (the new-notification card) are placed here, below the operation messages. */
export const TOAST_SLOT_ID = "sl-toaster-extra";

export function Toaster() {
  const list = useSyncExternalStore(subscribe, snapshot, snapshot);
  return createPortal(
    <div className="sl-toaster" aria-live="polite">
      {list.map((item) => {
        const { box, icon, Icon } = STYLE[item.kind];
        return (
          <div
            key={item.id}
            role={item.kind === "error" ? "alert" : "status"}
            className={`sl-toast ${item.leaving ? "sl-toast-leave" : ""} relative flex w-full items-start gap-3 overflow-hidden rounded-xl border bg-white py-3 pl-3 pr-9 text-sm text-slate-800 shadow-xl ${box}`}
            onMouseEnter={() => window.clearTimeout(timers.get(item.id))}
            onMouseLeave={() => schedule(item.id, item.kind)}
          >
            <span className={`mt-0.5 flex h-7 w-7 shrink-0 items-center justify-center rounded-full ${icon}`}>
              <Icon className="h-4 w-4" aria-hidden="true" />
            </span>
            <p className="min-w-0 flex-1 whitespace-pre-line break-words pt-1 font-medium leading-snug">{item.text}</p>
            <button
              type="button"
              onClick={() => dismiss(item.id)}
              aria-label={t("Đóng")}
              className="absolute right-2 top-2 rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
            >
              <X className="h-4 w-4" aria-hidden="true" />
            </button>
            <span className={`sl-toast-bar absolute bottom-0 left-0 h-0.5 ${BAR[item.kind]}`} style={{ animationDuration: `${SHOW_MS[item.kind]}ms` }} />
          </div>
        );
      })}
      <div id={TOAST_SLOT_ID} />
    </div>,
    document.body,
  );
}
