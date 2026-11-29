import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
// Building blocks shared by the maintenance screens. Visual language follows the existing portal pages
// (rounded-2xl/3xl cards, #18B878 primary, #102A43 text, #60758A muted, #E1E9E6 borders).

import { useEffect, useMemo, useState, type ReactNode } from "react";
import { ArrowRight, CheckCircle2, TriangleAlert } from "lucide-react";
import { useAuth } from "../../../auth";
import { createMaintenanceApi } from "../../data/datasources/maintenanceApi";
import {
  AVAILABILITY_LABEL,
  COST_PARTY_LABEL,
  EVENT_LABEL,
  IMAGE_RULES,
  PRIORITY_LABEL,
  hasImageSignature,
  PROGRESS_LABEL,
  ROLE_LABEL,
  STATUS_LABEL,
  type AiDiagnosisSummary,
  type Assessment,
  type Attachment,
  type Availability,
  type Priority,
  type Quote,
  type RequestStatus,
  type TaskProgress,
  type TimelineEvent,
} from "../../domain/entities/maintenance";
import { formatDateTime, formatMoney, parseApiDate } from "../../../../shared/lib/format";
import { faultText } from "../../../ai/domain/entities/ai";
import { locale, t } from "../../../../shared/i18n/language";

export function useMaintenanceApi() {
  const { authFetch } = useAuth();
  return useMemo(() => createMaintenanceApi(authFetch), [authFetch]);
}

// ------------------------------------------------------------------ formatting
export { formatDateTime, formatMoney, parseApiDate };

/** `<input type="datetime-local">` value → ISO UTC string for the API (empty stays empty). */
export function localInputToIso(value: string): string | undefined {
  return value ? new Date(value).toISOString() : undefined;
}

export const inputClass =
  "mt-1 w-full rounded-xl border border-slate-300 bg-white p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none disabled:bg-slate-50";

// ------------------------------------------------------------------ buttons
type ButtonProps = {
  children: ReactNode;
  onClick?: () => void;
  type?: "button" | "submit";
  variant?: "primary" | "secondary" | "danger" | "ghost";
  size?: "sm" | "md";
  disabled?: boolean;
  busy?: boolean;
};

export function Button({ children, onClick, type = "button", variant = "primary", size = "md", disabled, busy }: ButtonProps) {
  const base = `whitespace-nowrap ${size === "sm" ? "rounded-lg px-2.5 py-1.5 text-[11px]" : "rounded-xl px-4 py-2.5 text-xs"}`;
  const look = {
    primary: "bg-brand-600 text-white shadow-sm hover:bg-brand-700",
    secondary: "border border-slate-300 bg-white text-slate-900 hover:bg-slate-50",
    danger: "bg-rose-600 text-white shadow-sm hover:bg-rose-700",
    ghost: "text-slate-500 hover:bg-slate-50 hover:text-slate-900",
  }[variant];
  return (
    <button
      type={type}
      onClick={onClick}
      disabled={disabled || busy}
      className={`inline-flex items-center justify-center gap-1.5 font-bold transition-all disabled:cursor-not-allowed disabled:opacity-50 ${base} ${look}`}
    >
      {busy && <span className="h-3 w-3 animate-spin rounded-full border-2 border-current border-t-transparent" />}
      {children}
    </button>
  );
}

// ------------------------------------------------------------------ layout
export function PageBanner({ title, description, actions }: {
  eyebrow: string; title: string; description: string; actions?: ReactNode;
}) {
  return <WorkspaceHeading title={title} description={description} actions={actions} />;
}

const KPI_TONE = {
  green: { box: "bg-brand-100 text-brand-700", value: "text-slate-900" },
  blue: { box: "bg-blue-50 text-blue-600", value: "text-blue-700" },
  amber: { box: "bg-amber-50 text-amber-600", value: "text-amber-700" },
  purple: { box: "bg-purple-50 text-purple-600", value: "text-purple-700" },
  rose: { box: "bg-rose-50 text-rose-600", value: "text-rose-700" },
  emerald: { box: "bg-emerald-50 text-emerald-700", value: "text-emerald-700" },
  slate: { box: "bg-slate-100 text-slate-600", value: "text-slate-700" },
} as const;

export function KpiCard({ label, value, hint, tone = "green", icon }: {
  label: string; value: ReactNode; hint: string; tone?: keyof typeof KPI_TONE; icon: string;
}) {
  const style = KPI_TONE[tone];
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="flex items-center justify-between gap-2">
        <span className="min-w-0 truncate whitespace-nowrap text-xs font-bold uppercase tracking-wider text-slate-500" title={typeof label === "string" ? label : undefined}>{label}</span>
        <div className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-xl ${style.box}`}>
          <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
            <path d={icon} />
          </svg>
        </div>
      </div>
      <div className={`mt-3 text-3xl font-extrabold ${style.value}`}>{value}</div>
      <div className="mt-1 text-xs text-slate-500">{hint}</div>
    </div>
  );
}

export const ICONS = {
  inbox: "M20 13V6a2 2 0 00-2-2H6a2 2 0 00-2 2v7m16 0v5a2 2 0 01-2 2H6a2 2 0 01-2-2v-5m16 0h-2.586a1 1 0 00-.707.293l-2.414 2.414a1 1 0 01-.707.293h-3.172a1 1 0 01-.707-.293l-2.414-2.414A1 1 0 006.586 13H4",
  clock: "M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z",
  check: "M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z",
  alert: "M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z",
  lock: "M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z",
  wrench: "M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4 2.6-2.6z",
  users: "M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0z",
  history: "M3 12a9 9 0 109-9 9.75 9.75 0 00-6.74 2.74L3 8M3 3v5h5M12 7v5l4 2",
  plus: "M12 4v16m8-8H4",
  money: "M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z",
  refresh: "M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15",
} as const;

export function Icon({ path, className = "h-4 w-4" }: { path: string; className?: string }) {
  return (
    <svg className={className} fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
      <path d={path} />
    </svg>
  );
}

export function Tabs<T extends string>({ value, onChange, items }: {
  value: T; onChange: (value: T) => void; items: { value: T; label: string; count?: number }[];
}) {
  return (
    <div className="flex flex-wrap items-center gap-2">
      {items.map((item) => (
        <button
          key={item.value}
          type="button"
          aria-pressed={value === item.value}
          onClick={() => onChange(item.value)}
          className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
            value === item.value
              ? "bg-brand-600 text-white shadow-sm"
              : "border border-slate-300 bg-white text-slate-500 hover:bg-slate-50"
          }`}
        >
          {item.label}
          {item.count !== undefined && <span className="ml-1 opacity-80">({item.count})</span>}
        </button>
      ))}
    </div>
  );
}

export function Card({ children, className = "" }: { children: ReactNode; className?: string }) {
  return <div className={`rounded-2xl border border-slate-200 bg-white shadow-sm ${className}`}>{children}</div>;
}

export function SectionTitle({ children, right }: { children: ReactNode; right?: ReactNode }) {
  return (
    <div className="mb-2 flex items-center justify-between">
      <h4 className="text-[11px] font-bold uppercase tracking-wider text-slate-500">{children}</h4>
      {right}
    </div>
  );
}

// ------------------------------------------------------------------ feedback
export function ErrorBanner({ message, onClose }: { message: string | null; onClose?: () => void }) {
  if (!message) return null;
  return (
    <div className="flex items-start gap-2 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-700" role="alert">
      <Icon path={ICONS.alert} className="mt-0.5 h-4 w-4 shrink-0" />
      <span className="flex-1">{message}</span>
      {onClose && (
        <button type="button" onClick={onClose} className="font-bold text-rose-500 hover:text-rose-700" aria-label={t("Đóng")}>×</button>
      )}
    </div>
  );
}

/** Success message that disappears by itself. */
export function Toast({ message, onDone }: { message: string | null; onDone: () => void }) {
  useEffect(() => {
    if (!message) return;
    const timer = window.setTimeout(onDone, 3500);
    return () => window.clearTimeout(timer);
  }, [message, onDone]);
  if (!message) return null;
  return (
    <div className="fixed bottom-6 right-6 z-[60] flex items-center gap-2 rounded-2xl border border-brand-200 bg-white px-4 py-3 text-xs font-semibold text-brand-700 shadow-card-hover" role="status">
      <Icon path={ICONS.check} className="h-4 w-4 text-brand-600" />
      {message}
    </div>
  );
}

export function EmptyState({ title, hint }: { title: string; hint?: string }) {
  return (
    <div className="p-12 text-center">
      <div className="mx-auto mb-3 flex h-12 w-12 items-center justify-center rounded-2xl bg-slate-50 text-slate-500">
        <Icon path={ICONS.inbox} className="h-6 w-6" />
      </div>
      <p className="text-sm font-semibold text-slate-900">{title}</p>
      {hint && <p className="mt-1 text-xs text-slate-500">{hint}</p>}
    </div>
  );
}

export function Loading({ text = t("Đang tải dữ liệu...") }: { text?: string }) {
  return (
    <div className="flex items-center justify-center gap-2 p-8 text-sm text-slate-500">
      <span className="h-4 w-4 animate-spin rounded-full border-2 border-brand-600 border-t-transparent" />
      {text}
    </div>
  );
}

// ------------------------------------------------------------------ badges
const STATUS_STYLE: Record<RequestStatus, [badge: string, dot: string]> = {
  Pending: ["bg-blue-50 text-blue-700", "bg-blue-500"],
  Assigned: ["bg-amber-50 text-amber-700", "bg-amber-500"],
  Accepted: ["bg-cyan-50 text-cyan-700", "bg-cyan-500"],
  InProgress: ["bg-purple-50 text-purple-700", "bg-purple-500"],
  Completed: ["bg-emerald-50 text-emerald-700", "bg-emerald-500"],
  Closed: ["bg-slate-100 text-slate-700", "bg-slate-500"],
  Rejected: ["bg-rose-50 text-rose-700", "bg-rose-500"],
  Cancelled: ["bg-rose-50 text-rose-700", "bg-rose-500"],
};

export function StatusBadge({ status }: { status: RequestStatus }) {
  const [badge, dot] = STATUS_STYLE[status] ?? STATUS_STYLE.Closed;
  return (
    <span className={`inline-flex items-center gap-1 whitespace-nowrap rounded-full px-2.5 py-1 text-[11px] font-semibold ${badge}`}>
      <span className={`h-1.5 w-1.5 rounded-full ${dot}`} />
      {STATUS_LABEL[status] ?? status}
    </span>
  );
}

const PRIORITY_STYLE: Record<Priority, string> = {
  Urgent: "bg-rose-600 text-white",
  High: "bg-rose-100 text-rose-800",
  Medium: "bg-amber-100 text-amber-800",
  Low: "bg-slate-100 text-slate-700",
};

export function PriorityBadge({ priority }: { priority: Priority }) {
  return (
    <span className={`inline-flex whitespace-nowrap rounded-md px-2 py-0.5 text-[11px] font-bold ${PRIORITY_STYLE[priority]}`}>
      {PRIORITY_LABEL[priority] ?? priority}
    </span>
  );
}

const PROGRESS_STYLE: Record<TaskProgress, string> = {
  Assigned: "bg-amber-50 text-amber-700",
  Accepted: "bg-cyan-50 text-cyan-700",
  InProgress: "bg-purple-50 text-purple-700",
  Completed: "bg-emerald-50 text-emerald-700",
  Failed: "bg-rose-50 text-rose-700",
  Cancelled: "bg-slate-100 text-slate-600",
};

export function ProgressBadge({ progress }: { progress: TaskProgress }) {
  return (
    <span className={`inline-flex whitespace-nowrap rounded-full px-2.5 py-1 text-[11px] font-semibold ${PROGRESS_STYLE[progress]}`}>
      {PROGRESS_LABEL[progress] ?? progress}
    </span>
  );
}

const AVAILABILITY_STYLE: Record<Availability, string> = {
  Available: "bg-emerald-50 text-emerald-700",
  Busy: "bg-amber-50 text-amber-700",
  Off: "bg-slate-100 text-slate-600",
};

export function AvailabilityBadge({ availability }: { availability: Availability }) {
  return (
    <span className={`inline-flex whitespace-nowrap rounded-full px-2.5 py-1 text-[11px] font-bold ${AVAILABILITY_STYLE[availability]}`}>
      {AVAILABILITY_LABEL[availability] ?? availability}
    </span>
  );
}

// ------------------------------------------------------------------ overlays
export function Modal({ title, subtitle, onClose, children, footer, wide }: {
  title: string; subtitle?: string; onClose: () => void; children: ReactNode; footer?: ReactNode; wide?: boolean;
}) {
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => event.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div
        className={`flex max-h-[90vh] w-full flex-col rounded-3xl border border-slate-200 bg-white shadow-2xl ${wide ? "max-w-2xl" : "max-w-lg"}`}
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
        aria-modal="true"
      >
        <div className="flex items-start justify-between border-b border-slate-200 p-6 pb-4">
          <div>
            <h3 className="text-lg font-bold text-slate-900">{title}</h3>
            {subtitle && <p className="mt-0.5 text-xs text-slate-500">{subtitle}</p>}
          </div>
          <button type="button" onClick={onClose} className="rounded-full p-1.5 text-slate-500 hover:bg-slate-50" aria-label={t("Đóng")}>
            <Icon path="M6 18L18 6M6 6l12 12" className="h-5 w-5" />
          </button>
        </div>
        <div className="flex-1 space-y-4 overflow-y-auto p-6">{children}</div>
        {footer && <div className="flex justify-end gap-3 border-t border-slate-200 p-4 px-6">{footer}</div>}
      </div>
    </div>
  );
}

/** Right-hand panel for record details. */
export function Drawer({ title, subtitle, onClose, children, actions }: {
  title: ReactNode; subtitle?: ReactNode; onClose: () => void; children: ReactNode; actions?: ReactNode;
}) {
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => event.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-40 flex justify-end bg-black/30 backdrop-blur-[2px]" onMouseDown={onClose}>
      <aside
        className="flex h-full w-full max-w-2xl flex-col border-l border-slate-200 bg-slate-50 shadow-2xl"
        onMouseDown={(event) => event.stopPropagation()}
      >
        <div className="flex items-start justify-between gap-4 border-b border-slate-200 bg-white p-6">
          <div className="min-w-0">
            <div className="text-lg font-bold text-slate-900">{title}</div>
            {subtitle && <div className="mt-1 text-xs text-slate-500">{subtitle}</div>}
          </div>
          <button type="button" onClick={onClose} className="rounded-full p-1.5 text-slate-500 hover:bg-slate-50" aria-label={t("Đóng")}>
            <Icon path="M6 18L18 6M6 6l12 12" className="h-5 w-5" />
          </button>
        </div>
        {actions && <div className="flex flex-wrap gap-2 border-b border-slate-200 bg-white px-6 py-3">{actions}</div>}
        <div className="flex-1 space-y-5 overflow-y-auto p-6">{children}</div>
      </aside>
    </div>
  );
}

export function Field({ label, required, hint, children }: { label: string; required?: boolean; hint?: string; children: ReactNode }) {
  return (
    <label className="block">
      <span className="text-xs font-bold text-slate-900">
        {label} {required && <span className="text-rose-500">*</span>}
      </span>
      {children}
      {hint && <span className="mt-1 block text-[11px] text-slate-500">{hint}</span>}
    </label>
  );
}

export function InfoGrid({ items }: { items: { label: string; value: ReactNode }[] }) {
  return (
    <dl className="grid grid-cols-2 gap-3 rounded-2xl border border-slate-200 bg-white p-4 text-xs">
      {items.map((item) => (
        <div key={item.label}>
          <dt className="text-[11px] text-slate-500">{item.label}</dt>
          <dd className="mt-0.5 font-semibold text-slate-900">{item.value}</dd>
        </div>
      ))}
    </dl>
  );
}

// ------------------------------------------------------------------ images
/**
 * File picker for repair photos with client-side checks matching the API (JPEG/PNG/WebP, ≤ 5 MB, ≤ 5 files).
 * `max` lowers the limit when photos are already stored (UC-48).
 */
export function ImagePicker({ files, onChange, max = IMAGE_RULES.maxFiles }: {
  files: File[]; onChange: (files: File[]) => void; max?: number;
}) {
  const [error, setError] = useState<string | null>(null);
  const previews = useMemo(() => files.map((file) => URL.createObjectURL(file)), [files]);
  useEffect(() => () => previews.forEach((url) => URL.revokeObjectURL(url)), [previews]);

  const add = async (list: FileList | null) => {
    if (!list) return;
    const picked = Array.from(list);   // read before the first await: the input is cleared right after this call
    const bad = picked.find((f) => !(IMAGE_RULES.types as readonly string[]).includes(f.type) || f.size > IMAGE_RULES.maxBytes);
    if (bad) {
      setError(t("\"{0}\" không hợp lệ: chỉ nhận JPG, PNG, WebP tối đa 5 MB.", bad.name));
      return;
    }
    for (const file of picked) {
      if (!(await hasImageSignature(file))) {
        setError(t("\"{0}\" không đúng định dạng ảnh. Vui lòng chọn ảnh JPG, PNG hoặc WebP.", file.name));
        return;
      }
    }
    const next = [...files, ...picked];
    if (next.length > max) {
      setError(max < IMAGE_RULES.maxFiles ? t("Chỉ có thể thêm {0} ảnh nữa (tối đa {1} ảnh).", max, IMAGE_RULES.maxFiles) : t("Tối đa {0} ảnh.", max));
      return;
    }
    setError(null);
    onChange(next);
  };

  return (
    <div>
      <div className="flex flex-wrap gap-2">
        {previews.map((url, index) => (
          <div key={url} className="relative h-16 w-16 overflow-hidden rounded-xl border border-slate-300">
            <img src={url} alt={files[index]?.name} className="h-full w-full object-cover" />
            <button
              type="button"
              onClick={() => onChange(files.filter((_, i) => i !== index))}
              className="absolute right-0.5 top-0.5 flex h-5 w-5 items-center justify-center rounded-full bg-black/60 text-xs text-white"
              aria-label={t("Bỏ ảnh")}
            >
              ×
            </button>
          </div>
        ))}
        {files.length < max && (
          <label className="flex h-16 w-16 cursor-pointer flex-col items-center justify-center rounded-xl border border-dashed border-brand-600 bg-slate-50 text-[10px] font-bold text-brand-700 hover:bg-brand-100">
            <Icon path={ICONS.plus} className="h-4 w-4" />
            {t("Thêm ảnh")}
            <input
              type="file"
              accept={IMAGE_RULES.types.join(",")}
              multiple
              className="hidden"
              onChange={(event) => {
                void add(event.target.files);
                event.target.value = "";
              }}
            />
          </label>
        )}
      </div>
      <p className="mt-1 text-[11px] text-slate-500">{t("JPG / PNG / WebP, tối đa 5 ảnh, mỗi ảnh ≤ 5 MB.")}</p>
      {error && <p className="mt-1 text-[11px] font-semibold text-rose-600">{error}</p>}
    </div>
  );
}

const STAGE_LABEL: Record<Attachment["stage"], string> = { Report: t("Ảnh báo hỏng"), Before: t("Ảnh tiến độ"), After: t("Ảnh nghiệm thu") };

/** Object URL of a private request photo, loaded with the bearer token and released on unmount. */
function useAttachmentUrl(requestId: string, attachmentId: string) {
  const api = useMaintenanceApi();
  const [state, setState] = useState<{ url: string | null; failed: boolean }>({ url: null, failed: false });
  useEffect(() => {
    let url: string | null = null;
    let cancelled = false;
    setState({ url: null, failed: false });
    api.attachmentBlob(requestId, attachmentId)
      .then((blob) => {
        if (cancelled) return;
        url = URL.createObjectURL(blob);
        setState({ url, failed: false });
      })
      .catch(() => !cancelled && setState({ url: null, failed: true }));
    return () => {
      cancelled = true;
      if (url) URL.revokeObjectURL(url);
    };
  }, [api, requestId, attachmentId]);
  return state;
}

/** Thumbnail of a stored photo (UC-47); `onOpen` receives the loaded image URL. */
export function AttachmentThumb({ requestId, attachment, onOpen, dimmed, children }: {
  requestId: string;
  attachment: Attachment;
  onOpen?: (url: string) => void;
  dimmed?: boolean;
  children?: ReactNode;
}) {
  const { url, failed } = useAttachmentUrl(requestId, attachment.id);
  return (
    <div
      className={`relative h-20 w-20 overflow-hidden rounded-xl border border-slate-300 bg-slate-50 ${dimmed ? "opacity-40 grayscale" : ""}`}
      title={`${STAGE_LABEL[attachment.stage]} • ${formatDateTime(attachment.uploadedAt)}`}
    >
      {url ? (
        <button type="button" className="h-full w-full" onClick={() => onOpen?.(url)} aria-label={t("Xem ảnh lớn")}>
          <img src={url} alt={STAGE_LABEL[attachment.stage]} className="h-full w-full object-cover" />
        </button>
      ) : (
        <span className="flex h-full w-full items-center justify-center p-1 text-center text-[10px] text-slate-500">
          {failed ? t("Không tải được ảnh") : <span className="h-4 w-4 animate-spin rounded-full border-2 border-brand-600 border-t-transparent" />}
        </span>
      )}
      {children}
    </div>
  );
}

/** Full-size view of a photo; click anywhere to close. */
export function ImageLightbox({ url, onClose }: { url: string | null; onClose: () => void }) {
  if (!url) return null;
  return (
    <div className="fixed inset-0 z-[70] flex items-center justify-center bg-black/80 p-6" onMouseDown={onClose} role="dialog" aria-modal="true">
      <img src={url} alt={t("Ảnh sự cố")} className="max-h-full max-w-full rounded-2xl shadow-2xl" />
    </div>
  );
}

/**
 * Photos of a request. With `requestId` they are displayed (loaded through the API with the bearer token);
 * without it they are only listed.
 */
export function AttachmentList({ attachments, requestId }: { attachments: Attachment[]; requestId?: string }) {
  const [preview, setPreview] = useState<string | null>(null);
  if (attachments.length === 0) return <p className="text-xs italic text-slate-500">{t("Không có ảnh đính kèm.")}</p>;
  if (requestId) {
    return (
      <>
        <div className="flex flex-wrap gap-2">
          {attachments.map((a) => <AttachmentThumb key={a.id} requestId={requestId} attachment={a} onOpen={setPreview} />)}
        </div>
        <ImageLightbox url={preview} onClose={() => setPreview(null)} />
      </>
    );
  }
  return (
    <ul className="flex flex-wrap gap-2">
      {attachments.map((a) => (
        <li key={a.id} className="flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-2.5 py-1.5 text-[11px]" title={a.fileUrl}>
          <Icon path="M4 16l4.586-4.586a2 2 0 012.828 0L16 16m-2-2l1.586-1.586a2 2 0 012.828 0L20 14m-6-6h.01M6 20h12a2 2 0 002-2V6a2 2 0 00-2-2H6a2 2 0 00-2 2v12a2 2 0 002 2z" className="h-4 w-4 text-brand-700" />
          <span className="font-semibold text-slate-900">{STAGE_LABEL[a.stage]}</span>
          <span className="text-slate-500">{formatDateTime(a.uploadedAt)}</span>
        </li>
      ))}
    </ul>
  );
}

/** A long description (often a whole AI answer pasted in) shows its first lines, with a toggle for the rest. */
export function ExpandableText({ text, lines = 4 }: { text: string | null | undefined; lines?: number }) {
  const [open, setOpen] = useState(false);
  if (!text) return null;
  const long = text.length > 280 || text.split("\n").length > lines;
  return (
    <div className="mt-1">
      <p
        className="whitespace-pre-line break-words text-sm text-slate-500"
        style={!open && long ? { display: "-webkit-box", WebkitLineClamp: lines, WebkitBoxOrient: "vertical", overflow: "hidden" } : undefined}
      >
        {text}
      </p>
      {long && (
        <button type="button" onClick={() => setOpen((v) => !v)} className="mt-1 text-xs font-semibold text-brand-600 hover:underline">
          {open ? t("Thu gọn") : t("Xem thêm")}
        </button>
      )}
    </div>
  );
}

export function AiDiagnosisCard({ diagnosis }: { diagnosis: AiDiagnosisSummary | null }) {
  if (!diagnosis) return <p className="text-xs italic text-slate-500">{t("Không có chẩn đoán AI kèm theo.")}</p>;
  return (
    <div className="rounded-2xl border border-emerald-100 bg-brand-50 p-3 text-xs">
      <div className="flex items-center gap-1 font-bold text-brand-700">
        <Icon path="M13 10V3L4 14h7v7l9-11h-7z" className="h-3.5 w-3.5" />
        {/* AI codes such as AC_WATER_DRIP get the same readable names as on the AI page */}
        {diagnosis.faultLabel ? faultText({ faultLabel: diagnosis.faultLabel, fallback: false } as Parameters<typeof faultText>[0]) : t("Chưa có kết luận")}
        {diagnosis.equipmentType && <span className="font-normal text-slate-500">• {diagnosis.equipmentType}</span>}
      </div>
      {diagnosis.confidence !== null && (
        <div className="mt-0.5 text-[11px] text-slate-500">{t("Độ tin cậy:")} <b>{Math.round(diagnosis.confidence * 100)}%</b> {t("(chỉ mang tính tham khảo)")}</div>
      )}
      {diagnosis.guidance && <p className="mt-1 text-[11px] text-slate-500">{diagnosis.guidance}</p>}
    </div>
  );
}

// ------------------------------------------------------------------ timeline (BR-36)
/** Notes saved before the server wrote amounts the Vietnamese way read "150,000 đ"; show them as "150.000 đ". */
function tidyNote(note: string): string {
  if (locale !== "vi-VN") return note;
  return note.replace(/\b\d{1,3}(?:,\d{3})+\b/g, (n) => n.replace(/,/g, "."));
}

/** A row of a money breakdown: label on the left, amount on the right. */
function MoneyRow({ label, value, strong }: { label: ReactNode; value: number; strong?: boolean }) {
  return (
    <div className={`flex items-center justify-between gap-3 ${strong ? "text-sm font-bold text-slate-900" : "text-slate-600"}`}>
      <span>{label}</span>
      <span className="tabular-nums">{formatMoney(value)}</span>
    </div>
  );
}

const COST_PARTY_TONE: Record<Assessment["costParty"], string> = {
  Owner: "bg-slate-100 text-slate-700 ring-slate-200",
  Resident: "bg-brand-50 text-brand-700 ring-brand-100",
  Shared: "bg-brand-50 text-brand-700 ring-brand-100",
};

/** The owner's cost assessment as a small statement instead of the raw event text. */
function AssessmentStatement({ assessment, approvedQuote }: { assessment: Assessment; approvedQuote?: Quote }) {
  const matches = approvedQuote && approvedQuote.totalCost === assessment.totalCost;
  return (
    <div className="mt-2 rounded-xl border border-slate-200 bg-slate-50/70 p-3">
      <div className="space-y-1">
        {assessment.materialCost != null && <MoneyRow label={t("Tiền vật tư")} value={assessment.materialCost} />}
        {assessment.laborCost != null && <MoneyRow label={t("Tiền công")} value={assessment.laborCost} />}
      </div>
      <div className="my-2 border-t border-dashed border-slate-300" />
      <MoneyRow label={t("Tổng chi phí")} value={assessment.totalCost} strong />
      <div className="mt-2 flex flex-wrap items-center justify-between gap-2">
        <span className={`rounded-full px-2.5 py-0.5 text-[11px] font-semibold ring-1 ${COST_PARTY_TONE[assessment.costParty]}`}>
          {COST_PARTY_LABEL[assessment.costParty]}
        </span>
        {assessment.residentShare > 0 && (
          <span className="text-[11px] text-slate-500">{t("Cư dân trả")} <b className="text-slate-900">{formatMoney(assessment.residentShare)}</b></span>
        )}
      </div>
      {approvedQuote && (
        <p className={`mt-2 flex items-center gap-1 text-[11px] font-semibold ${matches ? "text-emerald-700" : "text-amber-700"}`}>
          {matches ? <CheckCircle2 size={13} aria-hidden /> : <TriangleAlert size={13} aria-hidden />}
          {matches ? t("Khớp báo giá đã duyệt") : t("Khác báo giá đã duyệt")} ({formatMoney(approvedQuote.totalCost)})
        </p>
      )}
      {assessment.note && (
        <p className="mt-2 border-l-4 border-slate-300 pl-3 text-slate-700">
          <span className="text-[11px] font-semibold uppercase tracking-wide text-slate-400">{t("Ghi chú")}</span>
          <br />
          {assessment.note}
        </p>
      )}
    </div>
  );
}

/** The quote a technician sent, as a small receipt. */
function QuoteStatement({ quote }: { quote: Quote }) {
  return (
    <div className="mt-2 rounded-xl border border-slate-200 bg-slate-50/70 p-3">
      <div className="space-y-1">
        <MoneyRow label={t("Tiền vật tư")} value={quote.materialCost} />
        <MoneyRow label={t("Tiền công")} value={quote.laborCost} />
      </div>
      <div className="my-2 border-t border-dashed border-slate-300" />
      <MoneyRow label={t("Tổng báo giá")} value={quote.totalCost} strong />
      {quote.note && <p className="mt-2 border-l-4 border-slate-300 pl-3 italic text-slate-700">{quote.note}</p>}
    </div>
  );
}

/** The quote created by this event: same technician, submitted within a minute of it. */
function quoteOf(event: TimelineEvent, quotes: Quote[]): Quote | undefined {
  const at = parseApiDate(event.createdAt)?.getTime();
  if (at == null) return undefined;
  return quotes
    .filter((q) => q.submittedBy === event.actorUserId)
    .map((q) => ({ q, gap: Math.abs((parseApiDate(q.submittedAt)?.getTime() ?? Infinity) - at) }))
    .filter((x) => x.gap <= 60_000)
    .sort((a, b) => a.gap - b.gap)[0]?.q;
}

function StatusChip({ status, strong }: { status: string; strong?: boolean }) {
  return (
    <span className={`rounded-full px-2 py-0.5 text-[10px] font-semibold ${strong ? "bg-brand-600 text-white" : "bg-slate-100 text-slate-600"}`}>
      {STATUS_LABEL[status as RequestStatus] ?? status}
    </span>
  );
}

/**
 * `requestId` lets the photos of each entry be displayed (see {@link AttachmentList}). When the quotes and the
 * assessment are given, quote and assessment events are shown as statements instead of their raw text.
 */
export function Timeline({ events, requestId, quotes = [], assessment = null }: {
  events: TimelineEvent[];
  requestId?: string;
  quotes?: Quote[];
  assessment?: Assessment | null;
}) {
  if (events.length === 0) return <p className="text-xs italic text-slate-500">{t("Chưa có hoạt động nào.")}</p>;
  const approvedQuote = [...quotes].reverse().find((q) => q.status === "Approved");
  return (
    <ol className="relative space-y-4 border-l-2 border-brand-100 pl-5">
      {events.map((e) => {
        const quote = e.action === "QuoteSubmitted" ? quoteOf(e, quotes) : undefined;
        const assessed = e.action === "Assessed" && assessment ? assessment : null;
        return (
          <li key={e.id} className="relative">
            <span className="absolute -left-[27px] top-0.5 flex h-4 w-4 items-center justify-center rounded-full border-2 border-white bg-brand-600 shadow" />
            <div className="rounded-2xl border border-slate-200 bg-white p-3 text-xs shadow-sm">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className="font-bold text-slate-900">{EVENT_LABEL[e.action] ?? e.action}</span>
                <span className="text-[11px] text-slate-500">{formatDateTime(e.createdAt)}</span>
              </div>
              <div className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1 text-[11px] text-slate-500">
                <span>
                  {t("bởi")} <b className="text-slate-900">{e.actorName}</b> ({ROLE_LABEL[e.actorRole] ?? e.actorRole})
                </span>
                {e.fromStatus && e.toStatus && e.fromStatus !== e.toStatus && (
                  <span className="flex items-center gap-1">
                    <StatusChip status={e.fromStatus} />
                    <ArrowRight size={12} className="text-slate-400" aria-hidden />
                    <StatusChip status={e.toStatus} strong />
                  </span>
                )}
              </div>
              {assessed ? (
                <AssessmentStatement assessment={assessed} approvedQuote={approvedQuote} />
              ) : quote ? (
                <QuoteStatement quote={quote} />
              ) : (
                e.note && <p className="mt-1.5 whitespace-pre-line rounded-lg bg-slate-50 p-2 text-slate-900">{tidyNote(e.note)}</p>
              )}
              {e.attachments.length > 0 && <div className="mt-2"><AttachmentList attachments={e.attachments} requestId={requestId} /></div>}
            </div>
          </li>
        );
      })}
    </ol>
  );
}
