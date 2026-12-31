import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { AuthError, resendCountdown } from "../../domain/auth";
import { errorMessage } from "../AuthProvider";
import { Alert, AuthShell, Modal, OtpField, ResendButton, SubmitButton, TextField } from "../components";
import { validateEmail, validateOtp } from "../validators";
import { t } from "../../../../shared/i18n/language";

interface SentCode {
  /** Server message (BR-06 wording): code sent if the email is registered, or the code sent a moment ago is still valid. */
  message: string;
  retryAfterSeconds: number;
}

/** SCR-05 Forgot Password + DLG-01 OTP Verification Popup (UC-04 steps 1–2). */
export function ForgotPasswordPage() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [emailError, setEmailError] = useState<string>();
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [sent, setSent] = useState<SentCode | null>(null);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const error = validateEmail(email);
    setEmailError(error);
    setFormError(undefined);
    if (error) return;

    setBusy(true);
    try {
      // BR-06: the popup opens whether or not the email is registered.
      const { data, message } = await authApi.forgotPassword(email.trim());
      setSent({
        message: message ?? t("Nếu email {0} đã đăng ký, mã xác thực đã được gửi tới email đó.", email.trim()),
        retryAfterSeconds: data.retryAfterSeconds,
      });
    } catch (err) {
      if (err instanceof AuthError && err.field === "email") {
        setEmailError(err.message); // invalid email format (MSG03)
      } else {
        setFormError(errorMessage(err)); // rate limited, network …
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      eyebrow={t("Quên mật khẩu")}
      title={t("Tìm lại tài khoản.")}
      subtitle={t("Nhập email đã đăng ký để nhận mã đặt lại mật khẩu.")}
      footer={
        <Link to="/login" className="font-medium text-blue-700 hover:underline">
          {t("Quay lại đăng nhập")}
        </Link>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        <ErrorToast message={formError} />
        <TextField
          label={t("Email đã đăng ký")}
          placeholder="ban@example.com"
          name="email"
          type="email"
          autoComplete="email"
          autoFocus
          value={email}
          onChange={(e) => {
            setEmail(e.target.value);
            if (emailError) setEmailError(undefined);
            if (formError) setFormError(undefined);
          }}
          error={emailError}
        />
        <SubmitButton busy={busy}>{t("Gửi mã xác thực")}</SubmitButton>
      </form>

      {sent && (
        <OtpPopup
          email={email.trim()}
          sent={sent}
          onClose={() => setSent(null)}
          onVerified={(code) => navigate("/reset-password", { state: { email: email.trim(), code } })}
        />
      )}
    </AuthShell>
  );
}

function OtpPopup({
  email,
  sent,
  onClose,
  onVerified,
}: {
  email: string;
  sent: SentCode;
  onClose: () => void;
  onVerified: (code: string) => void;
}) {
  const [code, setCode] = useState("");
  const [error, setError] = useState<string>();
  const [notice, setNotice] = useState(sent.message);
  const [busy, setBusy] = useState(false);

  async function verify(event: FormEvent) {
    event.preventDefault();
    const invalid = validateOtp(code);
    setError(invalid);
    if (invalid) return;
    setBusy(true);
    try {
      await authApi.verifyResetOtp(email, code);
      onVerified(code);
    } catch (err) {
      setError(errorMessage(err)); // MSG09
    } finally {
      setBusy(false);
    }
  }

  return (
    <Modal title={t("Nhập mã xác thực")} onClose={onClose}>
      <form className="space-y-4" onSubmit={verify} noValidate>
        <Alert kind="info">{notice}</Alert>
        <OtpField
          value={code}
          onChange={(val) => {
            setCode(val);
            if (error) setError(undefined);
          }}
          error={error}
        />
        <div className="flex items-center justify-between">
          <button type="button" onClick={onClose} className="text-sm text-slate-500 hover:underline">
            {t("Huỷ")}
          </button>
          <ResendButton
            initialSeconds={resendCountdown(sent.retryAfterSeconds)}
            onResend={async () => {
              const { data, message } = await authApi.sendOtp(email, "PASSWORD_RESET");
              if (data.retryAfterSeconds === 0) setCode("");
              setNotice(message ?? t("Nếu email {0} đã đăng ký, mã mới đã được gửi.", email));
              return data.retryAfterSeconds;
            }}
          />
        </div>
        <SubmitButton busy={busy}>{t("Xác nhận")}</SubmitButton>
      </form>
    </Modal>
  );
}
