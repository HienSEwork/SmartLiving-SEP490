import { useEffect, useState, type InputHTMLAttributes, type ReactNode } from "react";
import { OTP_LENGTH, OTP_RESEND_SECONDS } from "../domain/auth";

/** Centered card used by every public auth screen. */
export function AuthShell({ title, subtitle, children, footer }: { title: string; subtitle?: string; children: ReactNode; footer?: ReactNode }) {
  return (
    <main className="flex min-h-screen items-center justify-center bg-[#f4f7f2] px-4 py-10">
      <div className="w-full max-w-md">
        <p className="text-center text-xs font-extrabold tracking-[0.16em] text-forest-700">SMARTLIVING</p>
        <section className="mt-3 rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
          <h1 className="text-2xl font-semibold text-slate-900">{title}</h1>
          {subtitle && <p className="mt-1 text-sm text-slate-500">{subtitle}</p>}
          <div className="mt-6">{children}</div>
        </section>
        {footer && <div className="mt-4 text-center text-sm text-slate-600">{footer}</div>}
      </div>
    </main>
  );
}

type FieldProps = InputHTMLAttributes<HTMLInputElement> & { label: string; error?: string; hint?: string };

export function TextField({ label, error, hint, id, ...input }: FieldProps) {
  const fieldId = id ?? input.name;
  return (
    <label htmlFor={fieldId} className="block">
      <span className="text-sm font-medium text-slate-700">{label}</span>
      <input
        id={fieldId}
        {...input}
        aria-invalid={!!error}
        aria-describedby={error ? `${fieldId}-error` : undefined}
        className={`mt-1 block w-full rounded-lg border px-3 py-2 text-slate-900 outline-none transition focus:ring-2 ${
          error ? "border-red-400 focus:ring-red-200" : "border-slate-300 focus:border-forest-700 focus:ring-forest-100"
        }`}
      />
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
      className="w-full rounded-lg bg-forest-900 px-4 py-2.5 font-semibold text-white transition hover:bg-forest-700 disabled:cursor-not-allowed disabled:opacity-60"
    >
      {busy ? "Please wait…" : children}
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
      label="Verification code"
      name="code"
      inputMode="numeric"
      autoComplete="one-time-code"
      maxLength={OTP_LENGTH}
      placeholder="••••••"
      value={value}
      onChange={(e) => onChange(e.target.value.replace(/\D/g, "").slice(0, OTP_LENGTH))}
      error={error}
      hint={`Enter the ${OTP_LENGTH}-digit code sent to your email. It is valid for 5 minutes.`}
    />
  );
}

/** "Resend code" link with the server's 60-second cooldown. */
export function ResendButton({ onResend }: { onResend: () => Promise<void> }) {
  const [seconds, setSeconds] = useState(OTP_RESEND_SECONDS);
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
      className="text-sm font-medium text-forest-700 hover:underline disabled:cursor-not-allowed disabled:text-slate-400 disabled:no-underline"
      onClick={async () => {
        setBusy(true);
        try {
          await onResend();
          setSeconds(OTP_RESEND_SECONDS);
        } finally {
          setBusy(false);
        }
      }}
    >
      {seconds > 0 ? `Resend code in ${seconds}s` : "Resend code"}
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

  return (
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
    </div>
  );
}
