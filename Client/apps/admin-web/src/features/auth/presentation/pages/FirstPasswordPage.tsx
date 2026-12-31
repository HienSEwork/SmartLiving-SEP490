import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useState, type FormEvent } from "react";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage, useAuth } from "../AuthProvider";
import { Alert, AuthShell, SubmitButton, TextField } from "../components";
import { hasErrors, required, validateConfirmation, validatePassword, type FieldErrors } from "../validators";
import { t } from "../../../../shared/i18n/language";

type Field = "currentPassword" | "newPassword" | "confirmPassword";

/**
 * UC-05 at the first sign-in of an account an owner created: the temporary password is replaced before the portal
 * opens (the API refuses everything else until then).
 */
export function FirstPasswordPage() {
  const { user, getAccessToken, applySession, logout } = useAuth();
  const [current, setCurrent] = useState("");
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [errors, setErrors] = useState<FieldErrors<Field>>({});
  const [failure, setFailure] = useState<string>();
  const [busy, setBusy] = useState(false);

  const type = (field: Field, set: (value: string) => void) => (value: string) => {
    set(value);
    if (errors[field]) setErrors((previous) => ({ ...previous, [field]: undefined }));
  };

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next: FieldErrors<Field> = {
      currentPassword: required(current, t("mật khẩu tạm")),
      newPassword: validatePassword(password, t("mật khẩu mới")),
      confirmPassword: validateConfirmation(password, confirm),
    };
    if (!next.newPassword && current && password === current) {
      next.newPassword = t("Mật khẩu mới phải khác mật khẩu hiện tại.");
    }
    setErrors(next);
    setFailure(undefined);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      const token = await getAccessToken();
      if (!token) {
        await logout();
        return;
      }
      const { data } = await authApi.changePassword(token, current, password, confirm);
      applySession(data); // the new session no longer asks for a password: the portal opens
    } catch (error) {
      if (error instanceof AuthError && error.status === 401) {
        await logout();
      } else if (error instanceof AuthError && error.field && ["currentPassword", "newPassword", "confirmPassword"].includes(error.field)) {
        setErrors({ [error.field as Field]: error.message });
      } else {
        setFailure(errorMessage(error));
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell title={t("Đặt mật khẩu mới")} subtitle={t("Bạn đang dùng mật khẩu tạm. Đặt mật khẩu riêng để tiếp tục.")}>
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        <ErrorToast message={failure} />
        <p className="text-sm text-slate-600">{t("Bạn đang đăng nhập bằng")} <b>{user?.email}</b></p>
        <TextField label={t("Mật khẩu tạm")} name="currentPassword" type="password" autoComplete="current-password"
          value={current} onChange={(e) => type("currentPassword", setCurrent)(e.target.value)} error={errors.currentPassword} />
        <TextField label={t("Mật khẩu mới")} name="newPassword" type="password" autoComplete="new-password"
          value={password} onChange={(e) => type("newPassword", setPassword)(e.target.value)} error={errors.newPassword}
          hint={t("Ít nhất 8 ký tự, gồm cả chữ và số.")} />
        <TextField label={t("Xác nhận mật khẩu mới")} name="confirmPassword" type="password" autoComplete="new-password"
          value={confirm} onChange={(e) => type("confirmPassword", setConfirm)(e.target.value)} error={errors.confirmPassword} />
        <SubmitButton busy={busy}>{t("Lưu mật khẩu mới")}</SubmitButton>
        <button type="button" onClick={() => void logout()}
          className="w-full rounded-lg border border-slate-300 px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">
          {t("Đăng xuất")}
        </button>
      </form>
    </AuthShell>
  );
}
