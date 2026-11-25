import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { errorMessage } from "../AuthProvider";
import { Alert, AuthShell, Modal, OtpField, ResendButton, SubmitButton, TextField } from "../components";
import { validateEmail, validateOtp } from "../validators";

/** SCR-05 Forgot Password + DLG-01 OTP Verification Popup (UC-04 steps 1–2). */
export function ForgotPasswordPage() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [emailError, setEmailError] = useState<string>();
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [otpOpen, setOtpOpen] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const error = validateEmail(email);
    setEmailError(error);
    setFormError(undefined);
    if (error) return;

    setBusy(true);
    try {
      await authApi.forgotPassword(email.trim());
      setOtpOpen(true); // BR-06: shown whether or not the email is registered
    } catch (err) {
      setFormError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="Quên mật khẩu"
      subtitle="Nhập email đã đăng ký. Chúng tôi sẽ gửi mã để đặt lại mật khẩu."
      footer={
        <Link to="/login" className="font-medium text-blue-700 hover:underline">
          Quay lại đăng nhập
        </Link>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {formError && <Alert>{formError}</Alert>}
        <TextField
          label="Email"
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
        <SubmitButton busy={busy}>Gửi mã</SubmitButton>
      </form>

      {otpOpen && (
        <OtpPopup
          email={email.trim()}
          onClose={() => setOtpOpen(false)}
          onVerified={(code) => navigate("/reset-password", { state: { email: email.trim(), code } })}
        />
      )}
    </AuthShell>
  );
}

function OtpPopup({ email, onClose, onVerified }: { email: string; onClose: () => void; onVerified: (code: string) => void }) {
  const [code, setCode] = useState("");
  const [error, setError] = useState<string>();
  // BR-06: the same wording whether or not the email is registered.
  const [notice, setNotice] = useState(`Nếu email ${email} đã đăng ký, mã xác thực đã được gửi tới email đó.`);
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
    <Modal title="Nhập mã xác thực" onClose={onClose}>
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
            Huỷ
          </button>
          <ResendButton
            onResend={async () => {
              await authApi.sendOtp(email, "PASSWORD_RESET");
              setCode("");
              setNotice(`Nếu email ${email} đã đăng ký, mã mới đã được gửi.`);
            }}
          />
        </div>
        <SubmitButton busy={busy}>Xác nhận</SubmitButton>
      </form>
    </Modal>
  );
}
