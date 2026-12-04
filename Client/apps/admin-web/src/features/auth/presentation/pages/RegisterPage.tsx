import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useState, type FormEvent } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { Building2, Store } from "lucide-react";
import { authApi } from "../../data/authApi";
import { AuthError, type RegisterInput, type RegistrationRole } from "../../domain/auth";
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
const EMPTY: RegisterInput = { role: "OWNER", fullName: "", email: "", phone: "", password: "", confirmPassword: "" };

/** The two accounts a guest can create; each signs in to its own portal. */
const ROLES: { value: RegistrationRole; title: string; text: string; Icon: typeof Building2 }[] = [
  { value: "OWNER", title: t("Chủ trọ"), text: t("Quản lý nhà trọ, phòng, cư dân, hợp đồng và hoá đơn của bạn."), Icon: Building2 },
  { value: "PROVIDER", title: t("Nhà cung cấp dịch vụ"), text: t("Giới thiệu dịch vụ của cơ sở bạn cho cư dân quanh đó."), Icon: Store },
];

/** SCR-02 Register (UC-01). Creates an owner or service provider account in status Unverified. */
export function RegisterPage() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [form, setForm] = useState<RegisterInput>({ ...EMPTY, role: params.get("role")?.toUpperCase() === "PROVIDER" ? "PROVIDER" : "OWNER" });
  const station = form.role === "PROVIDER";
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
      eyebrow={station ? t("Tạo tài khoản nhà cung cấp dịch vụ") : t("Tạo tài khoản chủ trọ")}
      title={station ? t("Mở cửa, đón khách quanh nhà.") : t("Mở nhà, đón người mới.")}
      picture="courtyard"
      subtitle={t("Chọn loại tài khoản. Mã xác thực sẽ được gửi qua email.")}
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
        <ErrorToast message={formError} />
        <fieldset>
          <legend className="text-sm font-medium text-slate-700">{t("Bạn đăng ký với vai trò")}</legend>
          <div className="mt-1 grid gap-2 sm:grid-cols-2">
            {ROLES.map(({ value, title, text, Icon }) => (
              <label key={value} className={`flex cursor-pointer gap-3 rounded-xl border p-3 transition ${
                form.role === value ? "border-blue-600 bg-blue-50 ring-2 ring-blue-100" : "border-slate-300 hover:bg-slate-50"}`}>
                <input type="radio" name="role" value={value} checked={form.role === value} className="sr-only"
                  onChange={() => setForm({ ...form, role: value })} />
                <Icon className={`mt-0.5 h-5 w-5 shrink-0 ${form.role === value ? "text-blue-700" : "text-slate-400"}`} aria-hidden="true" />
                <span>
                  <span className="block text-sm font-semibold text-slate-900">{title}</span>
                  <span className="block text-xs text-slate-500">{text}</span>
                </span>
              </label>
            ))}
          </div>
          {errors.role && <span className="mt-1 block text-xs text-red-600">{errors.role}</span>}
        </fieldset>
        <TextField label={station ? t("Họ và tên người quản lý cơ sở") : t("Họ và tên")} name="fullName" autoComplete="name" value={form.fullName}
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
