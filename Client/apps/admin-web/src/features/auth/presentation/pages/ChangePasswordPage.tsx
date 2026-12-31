import { AccountSummary } from "../../../../shared/ui/AccountSummary";
import { useState, type FormEvent } from "react";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage, useAuth } from "../AuthProvider";
import { Alert, SubmitButton, TextField } from "../components";
import { hasErrors, required, validateConfirmation, validatePassword, type FieldErrors } from "../validators";
import { useToastMessage } from "../../../../shared/ui/Toaster";
import { t } from "../../../../shared/i18n/language";

type Field = "currentPassword" | "newPassword" | "confirmPassword";

/** SCR-07 Change Password (UC-05). Other devices are signed out; this one keeps a new session. */
export function ChangePasswordPage() {
  const { user, getAccessToken, applySession, logout } = useAuth();
  const [current, setCurrent] = useState("");
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [errors, setErrors] = useState<FieldErrors<Field>>({});
  const [notice, setNotice] = useState<{ kind: "success" | "error"; text: string }>();
  useToastMessage(notice, () => setNotice(undefined));
  const [busy, setBusy] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next: FieldErrors<Field> = {
      currentPassword: required(current, t("mật khẩu hiện tại")),
      newPassword: validatePassword(password, t("mật khẩu mới")),
      confirmPassword: validateConfirmation(password, confirm),
    };

    if (!next.newPassword && current && password === current) {
      next.newPassword = t("Mật khẩu mới phải khác mật khẩu hiện tại.");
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
      setNotice({ kind: "success", text: message ?? t("Đổi mật khẩu thành công.") });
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
    <section className="sl-account-page">
      <header className="sl-account-heading">
        <h1>{t("Đổi mật khẩu")}</h1>
        <p>{t("Thay đổi mật khẩu đăng nhập cho tài khoản của bạn.")}</p>
      </header>
      <div className="sl-account-columns">
        <div className="sl-account-card sl-account-password">
          <h2>{t("Bảo mật tài khoản")}</h2>
          <form className="mt-6 space-y-4" onSubmit={onSubmit} noValidate>
            <TextField
              label={t("Mật khẩu hiện tại")}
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
              label={t("Mật khẩu mới")}
              name="newPassword"
              type="password"
              autoComplete="new-password"
              value={password}
              onChange={(e) => {
                setPassword(e.target.value);
                if (errors.newPassword) setErrors((prev) => ({ ...prev, newPassword: undefined }));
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
              }}
              error={errors.confirmPassword}
            />
            <div className="pt-2">
              <SubmitButton busy={busy}>{t("Lưu mật khẩu mới")}</SubmitButton>
            </div>
          </form>
          <p className="sl-account-note">{t("Sau khi đổi mật khẩu, các thiết bị khác sẽ đăng xuất. Bạn vẫn tiếp tục dùng được thiết bị này.")}</p>
        </div>
        {user && <AccountSummary title={t("Tài khoản đang dùng")} name={user.displayName} role={user.role}
          email={user.email} note={t("Sử dụng mật khẩu riêng có chữ cái và chữ số để bảo vệ tài khoản.")} />}
      </div>
    </section>
  );
}
