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
      currentPassword: required(current, "mật khẩu hiện tại"),
      newPassword: validatePassword(password, "mật khẩu mới"),
      confirmPassword: validateConfirmation(password, confirm),
    };

    if (!next.newPassword && current && password === current) {
      next.newPassword = "Mật khẩu mới phải khác mật khẩu hiện tại.";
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
      setNotice({ kind: "success", text: message ?? "Đổi mật khẩu thành công." });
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
      <div className="flex items-center space-x-2 text-blue-700">
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor" className="h-4 w-4">
          <path strokeLinecap="round" strokeLinejoin="round" d="M16.5 10.5V6.75a4.5 4.5 0 10-9 0v3.75m-.75 11.25h10.5a2.25 2.25 0 002.25-2.25v-6.75a2.25 2.25 0 00-2.25-2.25H6.75a2.25 2.25 0 00-2.25 2.25v6.75a2.25 2.25 0 002.25 2.25z" />
        </svg>
        <p className="text-xs font-bold tracking-[0.16em]">BẢO MẬT & TÀI KHOẢN</p>
      </div>
      <h2 className="mt-2 text-2xl font-semibold text-slate-900">Đổi mật khẩu</h2>
      <p className="mt-1 text-sm text-slate-500">
        Đổi mật khẩu định kỳ để giữ an toàn cho tài khoản. Bạn vẫn đăng nhập trên thiết bị này; các phiên đăng nhập khác sẽ bị đăng xuất.
      </p>
      <form className="mt-6 space-y-4" onSubmit={onSubmit} noValidate>
        {notice && <Alert kind={notice.kind}>{notice.text}</Alert>}
        <TextField
          label="Mật khẩu hiện tại"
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
          label="Mật khẩu mới"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          value={password}
          onChange={(e) => {
            setPassword(e.target.value);
            if (errors.newPassword) setErrors((prev) => ({ ...prev, newPassword: undefined }));
          }}
          error={errors.newPassword}
          hint="Ít nhất 8 ký tự, gồm cả chữ và số."
        />
        <TextField
          label="Xác nhận mật khẩu mới"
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
          <SubmitButton busy={busy}>Cập nhật mật khẩu</SubmitButton>
        </div>
      </form>
    </section>
  );
}
