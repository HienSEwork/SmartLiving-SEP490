import { useEffect, useState, type InputHTMLAttributes, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { Link } from "react-router-dom";
import { BrandMark, Wordmark } from "../../../shared/ui/PublicChrome";
import { OTP_LENGTH, OTP_RESEND_SECONDS, resendCountdown } from "../domain/auth";

const HIGHLIGHTS = [
  "Quản lý toà nhà, phòng và cư dân tập trung",
  "Hoá đơn điện nước, thanh toán minh bạch",
  "Yêu cầu bảo trì và theo dõi tiến độ 24/7",
];

/** Split screen used by every public auth screen: brand panel on large screens, form card on the right. */
export function AuthShell({ title, subtitle, children, footer }: { title: string; subtitle?: string; children: ReactNode; footer?: ReactNode }) {
  return (
    <main className="grid min-h-screen bg-slate-50 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.1fr)]">
      <aside className="relative hidden overflow-hidden bg-[#0B1B3F] lg:block">
        <img src="/assets/editorial-villa.jpg" alt="" className="absolute inset-0 h-full w-full object-cover opacity-40" />
        <div className="absolute inset-0 bg-gradient-to-br from-blue-900/90 via-[#0B1B3F]/80 to-blue-700/60" />
        <div className="relative flex h-full flex-col justify-between p-10 xl:p-14">
          <Link to="/" className="flex items-center gap-2.5 text-white">
            <BrandMark className="h-11 w-11" />
            <Wordmark tone="dark" className="text-xl" />
          </Link>
          <div>
            <h2 className="max-w-md text-3xl font-extrabold leading-tight text-white xl:text-4xl">
              Nền tảng quản lý nhà trọ thông minh
            </h2>
            <ul className="mt-6 space-y-3">
              {HIGHLIGHTS.map((text) => (
                <li key={text} className="flex items-center gap-3 text-sm text-blue-100">
                  <span className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-white/15 text-white">
                    <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={3} aria-hidden="true">
                      <path d="M5 12.5l4.5 4.5L19 7.5" />
                    </svg>
                  </span>
                  {text}
                </li>
              ))}
            </ul>
          </div>
          <p className="text-xs text-blue-200/80">Phần mềm quản lý nhà trọ cho chủ trọ</p>
        </div>
      </aside>

      <div className="flex flex-col px-4 py-8 sm:px-8">
        <div className="flex items-center justify-between">
          <Link to="/" className="flex items-center gap-2 lg:invisible">
            <BrandMark className="h-9 w-9" />
            <Wordmark className="text-base" />
          </Link>
          <Link to="/" className="text-sm font-medium text-slate-500 hover:text-blue-700">
            ← Về trang chủ
          </Link>
        </div>
        <div className="flex flex-1 items-center justify-center py-8">
          <div className="w-full max-w-md">
            <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8">
              <h1 className="text-2xl font-bold text-slate-900">{title}</h1>
              {subtitle && <p className="mt-1.5 text-sm text-slate-500">{subtitle}</p>}
              <div className="mt-6">{children}</div>
            </section>
            {footer && <div className="mt-5 text-center text-sm text-slate-600">{footer}</div>}
          </div>
        </div>
      </div>
    </main>
  );
}

type FieldProps = InputHTMLAttributes<HTMLInputElement> & {
  label: string;
  error?: string;
  hint?: string;
  showPasswordToggle?: boolean;
};

export function TextField({ label, error, hint, id, type, showPasswordToggle, ...input }: FieldProps) {
  const [show, setShow] = useState(false);
  const isPassword = type === "password";
  const shouldToggle = isPassword && (showPasswordToggle ?? true);
  const actualType = shouldToggle ? (show ? "text" : "password") : type;
  const fieldId = id ?? input.name;

  return (
    <label htmlFor={fieldId} className="block">
      <span className="text-sm font-medium text-slate-700">{label}</span>
      <div className="relative mt-1">
        <input
          id={fieldId}
          type={actualType}
          {...input}
          aria-invalid={!!error}
          aria-describedby={error ? `${fieldId}-error` : undefined}
          className={`block w-full rounded-xl border px-3.5 py-2.5 text-slate-900 outline-none transition focus:ring-2 ${
            shouldToggle ? "pr-10" : ""
          } ${
            error ? "border-red-400 focus:ring-red-200" : "border-slate-300 focus:border-blue-500 focus:ring-blue-100"
          }`}
        />
        {shouldToggle && (
          <button
            type="button"
            tabIndex={-1}
            onClick={() => setShow((v) => !v)}
            aria-label={show ? "Ẩn mật khẩu" : "Hiện mật khẩu"}
            className="absolute inset-y-0 right-0 flex items-center pr-3 text-slate-400 hover:text-slate-600 focus:outline-none"
          >
            {show ? (
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={1.5} stroke="currentColor" className="h-5 w-5">
                <path strokeLinecap="round" strokeLinejoin="round" d="M3.98 8.223A10.477 10.477 0 001.934 12C3.226 16.338 7.244 19.5 12 19.5c.993 0 1.953-.138 2.863-.395M6.228 6.228A10.45 10.45 0 0112 4.5c4.756 0 8.773 3.162 10.065 7.498a10.523 10.523 0 01-4.293 5.774M6.228 6.228L3 3m3.228 3.228l3.65 3.65m7.894 7.894L21 21m-3.228-3.228l-3.65-3.65m0 0a3 3 0 10-4.243-4.243m4.242 4.242L9.88 9.88" />
              </svg>
            ) : (
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={1.5} stroke="currentColor" className="h-5 w-5">
                <path strokeLinecap="round" strokeLinejoin="round" d="M2.036 12.322a1.012 1.012 0 010-.639C3.423 7.51 7.36 4.5 12 4.5c4.638 0 8.573 3.007 9.963 7.178.07.207.07.431 0 .639C20.577 16.49 16.64 19.5 12 19.5c-4.638 0-8.573-3.007-9.963-7.178z" />
                <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
            )}
          </button>
        )}
      </div>
      {error ? (
        <span id={`${fieldId}-error`} className="mt-1 block text-xs text-red-600">
          {error}
        </span>
      ) : (
        hint && <span className="mt-1 block text-xs text-slate-500">{hint}</span>
      )}
    </label>
  );
}

export function SubmitButton({ busy, children }: { busy: boolean; children: ReactNode }) {
  return (
    <button
      type="submit"
      disabled={busy}
      className="w-full rounded-xl bg-blue-600 px-4 py-3 font-semibold text-white shadow-sm transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60"
    >
      {busy ? "Vui lòng chờ…" : children}
    </button>
  );
}

export function Alert({ kind = "error", children }: { kind?: "error" | "success" | "info"; children: ReactNode }) {
  const tone = {
    error: "border-red-200 bg-red-50 text-red-700",
    success: "border-emerald-200 bg-emerald-50 text-emerald-800",
    info: "border-sky-200 bg-sky-50 text-sky-800",
  }[kind];
  return (
    <div role={kind === "error" ? "alert" : "status"} className={`rounded-lg border px-3 py-2 text-sm ${tone}`}>
      {children}
    </div>
  );
}

/** Six-digit OTP input (digits only). */
export function OtpField({ value, onChange, error }: { value: string; onChange: (value: string) => void; error?: string }) {
  return (
    <TextField
      label="Mã xác thực"
      name="code"
      inputMode="numeric"
      autoComplete="one-time-code"
      maxLength={OTP_LENGTH}
      placeholder="••••••"
      value={value}
      onChange={(e) => onChange(e.target.value.replace(/\D/g, "").slice(0, OTP_LENGTH))}
      error={error}
      hint={`Nhập mã ${OTP_LENGTH} chữ số đã gửi tới email. Mã có hiệu lực trong 5 phút.`}
    />
  );
}

/**
 * "Resend code" link that follows the server's resend cooldown: it starts from `initialSeconds` and, after a resend,
 * from the seconds the server returns (`onResend` resolves to the server's `retryAfterSeconds`, 0 when a code was sent).
 */
export function ResendButton({
  onResend,
  initialSeconds = OTP_RESEND_SECONDS,
}: {
  onResend: () => Promise<number>;
  initialSeconds?: number;
}) {
  const [seconds, setSeconds] = useState(initialSeconds);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (seconds <= 0) return;
    const timer = window.setTimeout(() => setSeconds((s) => s - 1), 1000);
    return () => window.clearTimeout(timer);
  }, [seconds]);

  return (
    <button
      type="button"
      disabled={seconds > 0 || busy}
      className="text-sm font-medium text-blue-700 hover:underline disabled:cursor-not-allowed disabled:text-slate-400 disabled:no-underline"
      onClick={async () => {
        setBusy(true);
        try {
          setSeconds(resendCountdown(await onResend()));
        } finally {
          setBusy(false);
        }
      }}
    >
      {seconds > 0 ? `Gửi lại mã sau ${seconds}s` : "Gửi lại mã"}
    </button>
  );
}

/** Popup / dialog (screen-flow notation DLG-xx). */
export function Modal({ title, children, onClose }: { title: string; children: ReactNode; onClose: () => void }) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  // Rendered into <body>: a parent with backdrop-filter or transform (the sticky top bar) would otherwise become the
  // containing block of this fixed overlay and clip the dialog to the bar.
  return createPortal(
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 px-4" onMouseDown={onClose}>
      <div
        role="dialog"
        aria-modal="true"
        aria-label={title}
        className="w-full max-w-sm rounded-2xl bg-white p-6 shadow-xl"
        onMouseDown={(e) => e.stopPropagation()}
      >
        <h2 className="text-lg font-semibold text-slate-900">{title}</h2>
        <div className="mt-4">{children}</div>
      </div>
    </div>,
    document.body,
  );
}
