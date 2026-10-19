import { useState, type FormEvent } from "react";
import { Link, Navigate, useLocation, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage } from "../AuthProvider";
import { Alert, AuthShell, SubmitButton, TextField } from "../components";
import { hasErrors, validateConfirmation, validatePassword, type FieldErrors } from "../validators";

interface LocationState {
  email?: string;
  code?: string;
}

/** SCR-06 Reset Password (UC-04 step 3). Reached only after the OTP popup succeeds. */
export function ResetPasswordPage() {
  const navigate = useNavigate();
  const { email, code } = (useLocation().state ?? {}) as LocationState;

  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [errors, setErrors] = useState<FieldErrors<"newPassword" | "confirmPassword">>({});
  const [formError, setFormError] = useState<{ text: string; expired: boolean }>();
  const [busy, setBusy] = useState(false);

  if (!email || !code) return <Navigate to="/forgot-password" replace />;

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next = {
      newPassword: validatePassword(password, "new password"),
      confirmPassword: validateConfirmation(password, confirm),
    };
    setErrors(next);
    setFormError(undefined);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      const { message } = await authApi.resetPassword(email!, code!, password, confirm);
      navigate("/login", { replace: true, state: { email, flash: message } });
    } catch (error) {
      if (error instanceof AuthError && (error.field === "newPassword" || error.field === "confirmPassword")) {
        setErrors({ [error.field]: error.message });
      } else {
        setFormError({ text: errorMessage(error), expired: error instanceof AuthError && error.code === "MSG09" });
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell title="Set a new password" subtitle={`For ${email}`}>
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {formError && (
          <Alert>
            {formError.text}{" "}
            {formError.expired && (
              <Link to="/forgot-password" className="font-medium underline">
                Request a new code
              </Link>
            )}
          </Alert>
        )}
        <TextField
          label="New password"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          autoFocus
          value={password}
          onChange={(e) => {
            setPassword(e.target.value);
            if (errors.newPassword) setErrors((prev) => ({ ...prev, newPassword: undefined }));
            if (formError) setFormError(undefined);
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
            if (formError) setFormError(undefined);
          }}
          error={errors.confirmPassword}
        />
        <SubmitButton busy={busy}>Reset password</SubmitButton>
      </form>
    </AuthShell>
  );
}
