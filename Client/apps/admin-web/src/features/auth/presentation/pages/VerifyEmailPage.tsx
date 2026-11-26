import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { errorMessage } from "../AuthProvider";
import { Alert, AuthShell, OtpField, ResendButton, SubmitButton, TextField } from "../components";
import { hasErrors, validateEmail, validateOtp, type FieldErrors } from "../validators";
import { resendCountdown } from "../../domain/auth";

interface LocationState {
  email?: string;
  flash?: string;
  warn?: boolean;
  /** Resend cooldown left on the server when the code was requested before opening this screen (login). */
  retryAfterSeconds?: number;
}

/** SCR-03 Verify Email (UC-06). */
export function VerifyEmailPage() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const state = (useLocation().state ?? {}) as LocationState;
  const knownEmail = state.email ?? params.get("email") ?? "";

  const [email, setEmail] = useState(knownEmail);
  const [code, setCode] = useState("");
  const [errors, setErrors] = useState<FieldErrors<"email" | "code">>({});
  const [notice, setNotice] = useState<{ kind: "success" | "error" | "info"; text: string } | undefined>(
    state.flash ? { kind: state.warn ? "info" : "success", text: state.flash } : undefined,
  );
  const [busy, setBusy] = useState(false);

  const [isEditingEmail, setIsEditingEmail] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next = { email: validateEmail(email), code: validateOtp(code) };
    setErrors(next);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      const { message } = await authApi.verifyEmail(email.trim(), code);
      navigate("/login", { replace: true, state: { email: email.trim(), flash: message } });
    } catch (error) {
      setErrors({ code: errorMessage(error) }); // MSG09
    } finally {
      setBusy(false);
    }
  }

  async function resend(): Promise<number> {
    const emailError = validateEmail(email);
    if (emailError) {
      setErrors({ email: emailError });
      throw new Error(emailError);
    }
    try {
      const { data, message } = await authApi.sendOtp(email.trim(), "EMAIL_VERIFICATION");
      if (data.retryAfterSeconds === 0) setCode("");
      setNotice({
        kind: data.retryAfterSeconds > 0 ? "info" : "success",
        text: message ?? `Nếu email ${email.trim()} đã đăng ký, mã OTP đã được gửi tới email đó.`, // MSG08, BR-06
      });
      return data.retryAfterSeconds;
    } catch (error) {
      setNotice({ kind: "error", text: errorMessage(error) });
      throw error;
    }
  }

  return (
    <AuthShell
      title="Xác thực email"
      subtitle="Nhập mã xác thực đã gửi tới email để kích hoạt tài khoản."
      footer={
        <Link to="/login" className="font-medium text-blue-700 hover:underline">
          Quay lại đăng nhập
        </Link>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {notice && <Alert kind={notice.kind}>{notice.text}</Alert>}
        {knownEmail && !isEditingEmail ? (
          <div className="flex items-center justify-between rounded-lg border border-slate-200 bg-slate-50 px-3 py-2.5 text-sm text-slate-700">
            <span>
              Mã đã gửi tới <b className="text-slate-900">{email}</b>
            </span>
            <button
              type="button"
              onClick={() => setIsEditingEmail(true)}
              className="text-xs font-semibold text-blue-700 hover:underline"
            >
              Đổi email
            </button>
          </div>
        ) : (
          <TextField
            label="Email"
            name="email"
            type="email"
            autoComplete="email"
            value={email}
            onChange={(e) => {
              setEmail(e.target.value);
              if (errors.email) setErrors((prev) => ({ ...prev, email: undefined }));
            }}
            error={errors.email}
          />
        )}
        <OtpField
          value={code}
          onChange={(val) => {
            setCode(val);
            if (errors.code) setErrors((prev) => ({ ...prev, code: undefined }));
          }}
          error={errors.code}
        />
        <div className="text-right">
          <ResendButton onResend={resend} initialSeconds={resendCountdown(state.retryAfterSeconds)} />
        </div>
        <SubmitButton busy={busy}>Xác thực tài khoản</SubmitButton>
      </form>
    </AuthShell>
  );
}
