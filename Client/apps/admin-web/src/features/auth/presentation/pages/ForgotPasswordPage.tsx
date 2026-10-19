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
      title="Forgot password"
      subtitle="Enter your registered email. We will send you a code to reset your password."
      footer={
        <Link to="/login" className="font-medium text-forest-700 hover:underline">
          Back to log in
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
        <SubmitButton busy={busy}>Send code</SubmitButton>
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
  const [notice, setNotice] = useState(`If ${email} is registered, a code has been sent to it.`);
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
    <Modal title="Enter verification code" onClose={onClose}>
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
            Cancel
          </button>
          <ResendButton
            onResend={async () => {
              await authApi.sendOtp(email, "PASSWORD_RESET");
              setCode("");
              setNotice(`A new code has been sent to ${email} if it is registered.`);
            }}
          />
        </div>
        <SubmitButton busy={busy}>Verify</SubmitButton>
      </form>
    </Modal>
  );
}
