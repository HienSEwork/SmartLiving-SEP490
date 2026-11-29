import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { AuthError, type RegisterInput } from "../../domain/auth";
import { errorMessage } from "../AuthProvider";
import { Alert, AuthShell, SubmitButton, TextField } from "../components";
import {
  hasErrors,
  required,
  validateConfirmation,
  validateEmail,
  validatePassword,
  validatePhone,
  type FieldErrors,
} from "../validators";
import { t } from "../../../../shared/i18n/language";

type Field = keyof RegisterInput;
const EMPTY: RegisterInput = { fullName: "", email: "", phone: "", password: "", confirmPassword: "" };

/** SCR-02 Register (UC-01). Creates a Property Owner account in status Unverified. */
export function RegisterPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState<RegisterInput>(EMPTY);
  const [errors, setErrors] = useState<FieldErrors<Field>>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  const set = (field: Field) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [field]: e.target.value });

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next: FieldErrors<Field> = {
      fullName: required(form.fullName, t("họ tên")),
      email: validateEmail(form.email),
      phone: validatePhone(form.phone),
      password: validatePassword(form.password),
      confirmPassword: validateConfirmation(form.password, form.confirmPassword),
    };
    setErrors(next);
    setFormError(undefined);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      const { data, message } = await authApi.register({ ...form, email: form.email.trim(), fullName: form.fullName.trim() });
      navigate("/verify-email", {
        state: { email: data.email, flash: message, warn: !data.otpSent },
      });
    } catch (error) {
      if (error instanceof AuthError && error.field && error.field in EMPTY) {
        setErrors({ [error.field]: error.message }); // MSG02 / MSG03 / MSG04 / password policy
      } else {
        setFormError(errorMessage(error));
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      eyebrow={t("Tạo tài khoản chủ trọ")}
      title={t("Mở nhà, đón người mới.")}
      picture="courtyard"
      subtitle={t("Tạo tài khoản chủ trọ. Mã xác thực sẽ được gửi qua email.")}
      footer={
        <>
          {t("Đã có tài khoản?")}{" "}
          <Link to="/login" className="font-medium text-blue-700 hover:underline">
            {t("Đăng nhập")}
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {formError && <Alert>{formError}</Alert>}
        <TextField label={t("Họ và tên")} name="fullName" autoComplete="name" value={form.fullName}
          onChange={set("fullName")} error={errors.fullName} />
        <TextField label="Email" name="email" type="email" autoComplete="email" value={form.email}
          onChange={set("email")} error={errors.email} />
        <TextField label={t("Số điện thoại (không bắt buộc)")} name="phone" type="tel" autoComplete="tel" value={form.phone}
          onChange={set("phone")} error={errors.phone} />
        <TextField label={t("Mật khẩu")} name="password" type="password" autoComplete="new-password" value={form.password}
          onChange={set("password")} error={errors.password}
          hint={t("Ít nhất 8 ký tự, gồm cả chữ và số.")} />
        <TextField label={t("Xác nhận mật khẩu")} name="confirmPassword" type="password" autoComplete="new-password"
          value={form.confirmPassword} onChange={set("confirmPassword")} error={errors.confirmPassword} />
        <SubmitButton busy={busy}>{t("Tạo tài khoản")}</SubmitButton>
      </form>
    </AuthShell>
  );
}
