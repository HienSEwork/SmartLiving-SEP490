import { useEffect, useId, useRef, useState, type InputHTMLAttributes, type ReactNode } from "react";
import { createPortal } from "react-dom";
export { PublicFormLayout as AuthShell } from "../../../shared/ui/PublicFormLayout";
import { OTP_LENGTH, OTP_RESEND_SECONDS, resendCountdown } from "../domain/auth";
import { t } from "../../../shared/i18n/language";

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
  const generatedId = useId();
  const fieldId = id ?? input.name ?? generatedId;

  return (
    <label htmlFor={fieldId} className="block">
      <span className="text-sm font-medium text-slate-700">{label}</span>
      <div className="relative mt-1">
        <input
          id={fieldId}
          type={actualType}
          {...input}
          aria-invalid={!!error}
          aria-describedby={error ? `${fieldId}-error` : hint ? `${fieldId}-hint` : undefined}
          className={`block w-full rounded-xl border px-3.5 py-2.5 text-slate-900 outline-none transition focus:ring-2 ${
            shouldToggle ? "pr-10" : ""
          } ${
            error ? "border-red-400 focus:ring-red-200" : "border-slate-300 focus:border-blue-500 focus:ring-blue-100"
          }`}
        />
        {shouldToggle && (
          <button
            type="button"
            aria-pressed={show}
            onClick={() => setShow((v) => !v)}
            aria-label={show ? t("Ẩn mật khẩu") : t("Hiện mật khẩu")}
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
        hint && <span id={`${fieldId}-hint`} className="mt-1 block text-xs text-slate-500">{hint}</span>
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
      {busy ? t("Vui lòng chờ…") : children}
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

/** One native field keeps paste, mobile autofill and screen-reader announcements intact. */
export function OtpField({ value, onChange, error }: { value: string; onChange: (value: string) => void; error?: string }) {
  const id = useId();
  const [cursor, setCursor] = useState(0);
  const digits = (text: string) => text.replace(/\D/g, "").slice(0, OTP_LENGTH);
  return (
    <label className="sl-otp" htmlFor={id}>
      <span className="sl-otp-label">{t("Mã xác thực")}</span>
      <span className="sl-otp-track">
        <input id={id} name="code" type="text" inputMode="numeric" autoComplete="one-time-code"
          maxLength={OTP_LENGTH} value={value} aria-invalid={Boolean(error)}
          aria-describedby={id + "-help"}
          onChange={(event) => onChange(digits(event.currentTarget.value))}
          onSelect={(event) => setCursor(event.currentTarget.selectionStart ?? 0)}
          onPaste={(event) => {
            event.preventDefault();
            const input = event.currentTarget;
            const start = input.selectionStart ?? 0, end = input.selectionEnd ?? start;
            const pasted = digits(event.clipboardData.getData("text"));
            const result = digits(value.slice(0, start) + pasted + value.slice(end));
            onChange(result);
            requestAnimationFrame(() => input.setSelectionRange(Math.min(start + pasted.length, result.length), Math.min(start + pasted.length, result.length)));
          }} />
        <span className="sl-otp-boxes" aria-hidden="true">
          {Array.from({ length: OTP_LENGTH }, (_, index) => <span key={index}
            data-current={index === Math.min(cursor, OTP_LENGTH - 1) || undefined}>{value[index]}</span>)}
        </span>
      </span>
      <span className={error ? "sl-otp-error" : "sl-otp-hint"} id={id + "-help"}>
        {error || t("Mã gồm 6 chữ số và có hiệu lực trong 5 phút.")}
      </span>
    </label>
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

  const [error, setError] = useState<string>();

  useEffect(() => {
    if (seconds <= 0) return;
    const timer = window.setTimeout(() => setSeconds((s) => s - 1), 1000);
    return () => window.clearTimeout(timer);
  }, [seconds]);

  return (
    <>
    <button
      type="button"
      disabled={seconds > 0 || busy}
      className="text-sm font-medium text-blue-700 hover:underline disabled:cursor-not-allowed disabled:text-slate-400 disabled:no-underline"
      onClick={async () => {
        setError(undefined);
        setBusy(true);
        try {
          setSeconds(resendCountdown(await onResend()));
        } catch (failure) {
          setError(failure instanceof Error ? failure.message : t("Chưa gửi được mã. Vui lòng thử lại."));
        } finally {
          setBusy(false);
        }
      }}
    >
      {seconds > 0 ? t("Gửi lại mã sau {0}s", seconds) : t("Gửi lại mã")}
    </button>
    {error && <span role="alert" className="block text-sm text-red-700">{error}</span>}
    </>
  );
}

/** Popup / dialog (screen-flow notation DLG-xx). */
export function Modal({ title, children, onClose }: { title: string; children: ReactNode; onClose: () => void }) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const node = dialog.current;
    if (!node) return;
    node.showModal();
    return () => node.close();
  }, []);
  return createPortal(
    <dialog ref={dialog} className="sl-auth-modal" aria-label={title}
      onCancel={(event) => { event.preventDefault(); onClose(); }}
      onMouseDown={(event) => {
        if (event.target !== event.currentTarget) return;
        const bounds = event.currentTarget.getBoundingClientRect();
        if (event.clientX < bounds.left || event.clientX > bounds.right || event.clientY < bounds.top || event.clientY > bounds.bottom) onClose();
      }}>
      <h2>{title}</h2>
      <div className="mt-4">{children}</div>
    </dialog>, document.body
  );
}
