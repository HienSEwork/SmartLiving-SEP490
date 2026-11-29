import { useEffect, type ReactNode } from "react";
import { CheckCircle2, Inbox, TriangleAlert, X } from "lucide-react";
import { ROLE_LABEL, STATUS_LABEL, type UserRole, type UserStatus } from "../../domain/user-admin";
import { formatDateTime as formatApiDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

// Small building blocks shared by the three FE-20 tabs.

export const formatDateTime = (iso: string | null) => formatApiDateTime(iso, t("Chưa có"));

const ROLE_TONE: Record<UserRole, string> = {
  ADMIN: "bg-violet-50 text-violet-700 ring-violet-200",
  OWNER: "bg-blue-50 text-blue-700 ring-blue-200",
  RESIDENT: "bg-slate-50 text-slate-700 ring-slate-200",
  TECHNICIAN: "bg-cyan-50 text-cyan-700 ring-cyan-200",
  PROVIDER: "bg-amber-50 text-amber-700 ring-amber-200",
};

export function RoleBadge({ role }: { role: UserRole }) {
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${ROLE_TONE[role]}`}>{ROLE_LABEL[role]}</span>;
}

const STATUS_TONE: Record<UserStatus, string> = {
  ACTIVE: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  LOCKED: "bg-rose-50 text-rose-700 ring-rose-200",
  UNVERIFIED: "bg-amber-50 text-amber-700 ring-amber-200",
};

export function StatusBadge({ status }: { status: UserStatus }) {
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${STATUS_TONE[status]}`}>{STATUS_LABEL[status]}</span>;
}

/** MSG01: nothing matches the current filters. */
export function EmptyState({ children = t("Không có dữ liệu phù hợp với điều kiện tìm kiếm.") }: { children?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-2 px-6 py-14 text-center text-sm text-slate-500">
      <Inbox className="h-8 w-8 text-slate-300" strokeWidth={1.5} aria-hidden="true" />
      {children}
    </div>
  );
}

export function ErrorBanner({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div role="alert" className="flex items-center justify-between gap-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
      <span className="flex items-center gap-2">
        <TriangleAlert className="h-4 w-4 shrink-0" aria-hidden="true" />
        {message}
      </span>
      {onRetry && (
        <button type="button" onClick={onRetry} className="shrink-0 font-semibold underline-offset-2 hover:underline">
          {t("Thử lại")}
        </button>
      )}
    </div>
  );
}

export function Toast({ message, onDone }: { message: string; onDone: () => void }) {
  useEffect(() => {
    const timer = window.setTimeout(onDone, 3500);
    return () => window.clearTimeout(timer);
  }, [message, onDone]);
  return (
    <div role="status" className="fixed bottom-6 right-6 z-50 flex items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
      <CheckCircle2 className="h-4 w-4 text-emerald-400" aria-hidden="true" />
      {message}
    </div>
  );
}

/** Confirmation dialog. Cancel, Escape or a click outside leaves everything unchanged (AC-03). */
export function ConfirmDialog({
  title,
  children,
  confirmLabel,
  tone = "primary",
  busy,
  error,
  confirmDisabled,
  onConfirm,
  onClose,
}: {
  title: string;
  children?: ReactNode;
  confirmLabel: string;
  tone?: "primary" | "danger";
  busy: boolean;
  error?: string;
  confirmDisabled?: boolean;
  onConfirm: () => void;
  onClose: () => void;
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && !busy && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [busy, onClose]);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={() => !busy && onClose()}>
      <div role="dialog" aria-modal="true" aria-label={title} className="w-full max-w-md rounded-2xl bg-white p-6 shadow-2xl" onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h2 className="text-lg font-bold text-slate-900">{title}</h2>
          <button type="button" onClick={onClose} disabled={busy} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="mt-3 space-y-3 text-sm text-slate-600">{children}</div>
        {error && <div className="mt-4"><ErrorBanner message={error} /></div>}
        <div className="mt-6 flex justify-end gap-2">
          <button type="button" onClick={onClose} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">
            {t("Huỷ")}
          </button>
          <button
            type="button"
            onClick={onConfirm}
            disabled={busy || confirmDisabled}
            className={`rounded-lg px-4 py-2 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:opacity-50 ${
              tone === "danger" ? "bg-rose-600 hover:bg-rose-700" : "bg-blue-600 hover:bg-blue-700"
            }`}
          >
            {busy ? t("Đang xử lý…") : confirmLabel}
          </button>
        </div>
      </div>
    </div>
  );
}

export const fieldClass =
  "w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";
