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
      setNotice({ kind: "success", text: message ?? "Operation completed successfully." });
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
    <section className="max-w-md rounded-2xl border border-slate-200 bg-white p-8">
      <p className="text-xs font-bold tracking-[0.16em] text-forest-700">ACCOUNT</p>
      <h2 className="mt-2 text-2xl font-semibold text-slate-900">Change password</h2>
      <p className="mt-1 text-sm text-slate-500">You will stay signed in here; other devices will be signed out.</p>
      <form className="mt-6 space-y-4" onSubmit={onSubmit} noValidate>
        {notice && <Alert kind={notice.kind}>{notice.text}</Alert>}
        <TextField label="Current password" name="currentPassword" type="password" autoComplete="current-password"
          value={current} onChange={(e) => setCurrent(e.target.value)} error={errors.currentPassword} />
        <TextField label="New password" name="newPassword" type="password" autoComplete="new-password" value={password}
          onChange={(e) => setPassword(e.target.value)} error={errors.newPassword}
          hint="At least 8 characters, including letters and numbers." />
        <TextField label="Confirm new password" name="confirmPassword" type="password" autoComplete="new-password"
          value={confirm} onChange={(e) => setConfirm(e.target.value)} error={errors.confirmPassword} />
        <SubmitButton busy={busy}>Change password</SubmitButton>
      </form>
    </section>
  );
}
