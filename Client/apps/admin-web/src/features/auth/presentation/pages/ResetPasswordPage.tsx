import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useState, type FormEvent } from "react";
import { Link, Navigate, useLocation, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage } from "../AuthProvider";
import { Alert, AuthShell, SubmitButton, TextField } from "../components";
import { hasErrors, validateConfirmation, validatePassword, type FieldErrors } from "../validators";
import { t } from "../../../../shared/i18n/language";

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
      newPassword: validatePassword(password, t("mật khẩu mới")),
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
    <AuthShell eyebrow={t("Đặt mật khẩu mới")} title={t("Đặt mật khẩu mới.")}
      subtitle={t("Tạo mật khẩu mới cho tài khoản {0}.", email)}
      footer={<Link to="/login">{t("Trở về đăng nhập")}</Link>}>
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        <ErrorToast message={formError && !formError.expired ? formError.text : null} />
        {formError?.expired && (
          <Alert>
            {formError.text}{" "}
            <Link to="/forgot-password" className="font-medium underline">
              {t("Yêu cầu mã mới")}
            </Link>
          </Alert>
        )}
        <TextField
          label={t("Mật khẩu mới")}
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
          hint={t("Ít nhất 8 ký tự, gồm cả chữ và số.")}
        />
        <TextField
          label={t("Xác nhận mật khẩu mới")}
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
        <SubmitButton busy={busy}>{t("Lưu mật khẩu mới")}</SubmitButton>
      </form>
    </AuthShell>
  );
}
