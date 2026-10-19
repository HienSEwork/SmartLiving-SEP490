import { useState, type FormEvent } from "react";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage, useAuth } from "../AuthProvider";
import { Alert, SubmitButton, TextField } from "../components";
import { hasErrors, required, validateConfirmation, validatePassword, type FieldErrors } from "../validators";

type Field = "currentPassword" | "newPassword" | "confirmPassword";

/** SCR-07 Change Password (UC-05). Other devices are signed out; this one keeps a new session. */
export function ChangePasswordPage() {
  const { getAccessToken, applySession, logout } = useAuth();
  const [current, setCurrent] = useState("");
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [errors, setErrors] = useState<FieldErrors<Field>>({});
  const [notice, setNotice] = useState<{ kind: "success" | "error"; text: string }>();
  const [busy, setBusy] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next: FieldErrors<Field> = {
      currentPassword: required(current, "current password"),
      newPassword: validatePassword(password, "new password"),
      confirmPassword: validateConfirmation(password, confirm),
    };

    if (!next.newPassword && current && password === current) {
      next.newPassword = "The new password must be different from your current password.";
    }

    setErrors(next);
    setNotice(undefined);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      const token = await getAccessToken();
      if (!token) {
        await logout();
        return;
      }
      const { data, message } = await authApi.changePassword(token, current, password, confirm);
      applySession(data);
      setCurrent("");
      setPassword("");
      setConfirm("");
      setNotice({ kind: "success", text: message ?? "Your password has been changed successfully." });
    } catch (error) {
      if (error instanceof AuthError && error.status === 401) {
        await logout();
      } else if (error instanceof AuthError && error.field && ["currentPassword", "newPassword", "confirmPassword"].includes(error.field)) {
        setErrors({ [error.field as Field]: error.message });
      } else {
        setNotice({ kind: "error", text: errorMessage(error) });
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
      <div className="flex items-center space-x-2 text-forest-700">
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor" className="h-4 w-4">
          <path strokeLinecap="round" strokeLinejoin="round" d="M16.5 10.5V6.75a4.5 4.5 0 10-9 0v3.75m-.75 11.25h10.5a2.25 2.25 0 002.25-2.25v-6.75a2.25 2.25 0 00-2.25-2.25H6.75a2.25 2.25 0 00-2.25 2.25v6.75a2.25 2.25 0 002.25 2.25z" />
        </svg>
        <p className="text-xs font-bold tracking-[0.16em]">SECURITY & ACCOUNT</p>
      </div>
      <h2 className="mt-2 text-2xl font-semibold text-slate-900">Change password</h2>
      <p className="mt-1 text-sm text-slate-500">
        Update your password regularly to keep your account safe. You will stay signed in on this device; all other active sessions will be revoked.
      </p>
      <form className="mt-6 space-y-4" onSubmit={onSubmit} noValidate>
        {notice && <Alert kind={notice.kind}>{notice.text}</Alert>}
        <TextField
          label="Current password"
          name="currentPassword"
          type="password"
          autoComplete="current-password"
          value={current}
          onChange={(e) => {
            setCurrent(e.target.value);
            if (errors.currentPassword) setErrors((prev) => ({ ...prev, currentPassword: undefined }));
          }}
          error={errors.currentPassword}
        />
        <TextField
          label="New password"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          value={password}
          onChange={(e) => {
            setPassword(e.target.value);
            if (errors.newPassword) setErrors((prev) => ({ ...prev, newPassword: undefined }));
          }}
          error={errors.newPassword}
          hint="At least 8 characters, including letters and numbers."
        />
        <TextField
          label="Confirm new password"
          name="confirmPassword"
          type="password"
          autoComplete="new-password"
          value={confirm}
          onChange={(e) => {
            setConfirm(e.target.value);
            if (errors.confirmPassword) setErrors((prev) => ({ ...prev, confirmPassword: undefined }));
          }}
          error={errors.confirmPassword}
        />
        <div className="pt-2">
          <SubmitButton busy={busy}>Update password</SubmitButton>
        </div>
      </form>
    </section>
  );
}
