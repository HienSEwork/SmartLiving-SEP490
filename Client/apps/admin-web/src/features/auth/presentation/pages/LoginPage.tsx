import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage, useAuth } from "../AuthProvider";
import { portalHome } from "../../../../shared/ui/PublicChrome";
import { Alert, AuthShell, SubmitButton, TextField } from "../components";
import { hasErrors, required, validateEmail, type FieldErrors } from "../validators";
import { t } from "../../../../shared/i18n/language";

interface LocationState {
  from?: string;
  flash?: string;
  email?: string;
}

// DEMO ONLY: seeded accounts of DB/seeds/V1_Demo_Accounts.sql, shown in development builds or when
// VITE_SHOW_DEMO_ACCOUNTS=true. Never enable it for a production deployment. The password is read from
// VITE_DEMO_PASSWORD (set it in the untracked .env.local) so no credential is committed.
const DEMO_PASSWORD: string = import.meta.env.VITE_DEMO_PASSWORD ?? "";
const SHOW_DEMO_ACCOUNTS =
  !!DEMO_PASSWORD && (import.meta.env.DEV || import.meta.env.VITE_SHOW_DEMO_ACCOUNTS === "true");
const DEMO_ACCOUNTS = [
  { email: "demo@smartliving.local", label: t("Chủ trọ") },
  { email: "admin@smartliving.local", label: t("Quản trị viên") },
  { email: "resident@smartliving.local", label: t("Cư dân") },
  { email: "technician@smartliving.local", label: t("Kỹ thuật viên") },
];

function DemoAccounts({ onPick }: { onPick: (email: string) => void }) {
  return (
    <div className="mt-6 rounded-xl border border-dashed border-amber-300 bg-amber-50/60 p-3">
      <p className="text-xs font-semibold text-amber-800">{t("Tài khoản demo (chỉ dùng để trình diễn) · bấm để điền sẵn")}</p>
      <div className="mt-2 grid grid-cols-2 gap-2">
        {DEMO_ACCOUNTS.map((account) => (
          <button
            key={account.email}
            type="button"
            onClick={() => onPick(account.email)}
            className="rounded-lg border border-amber-200 bg-white px-2.5 py-1.5 text-left text-xs hover:border-blue-300"
          >
            <span className="block font-semibold text-slate-800">{account.label}</span>
            <span className="block truncate text-[11px] text-slate-500">{account.email}</span>
          </button>
        ))}
      </div>
    </div>
  );
}

/** SCR-04 Login (UC-02). */
export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const state = (useLocation().state ?? {}) as LocationState;

  const [email, setEmail] = useState(state.email ?? "");
  const [password, setPassword] = useState("");
  const [errors, setErrors] = useState<FieldErrors<"email" | "password">>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const next = { email: validateEmail(email), password: required(password, t("mật khẩu")) };
    setErrors(next);
    setFormError(undefined);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      const session = await login(email.trim(), password);
      navigate(state.from ?? portalHome(session.user.role), { replace: true });
    } catch (error) {
      if (error instanceof AuthError && error.code === "EMAIL_NOT_VERIFIED") {
        // UC-02 A3: send a fresh code and continue on Verify Email.
        const sent = await authApi.sendOtp(email.trim(), "EMAIL_VERIFICATION").catch(() => undefined);
        navigate("/verify-email", {
          state: { email: email.trim(), flash: error.message, retryAfterSeconds: sent?.data.retryAfterSeconds },
        });
        return;
      }
      if (error instanceof AuthError && (error.field === "email" || error.field === "password")) {
        setErrors({ [error.field]: error.message });
      } else {
        setFormError(errorMessage(error)); // MSG07, account locked, rate limited, network …
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      eyebrow={t("Đăng nhập")}
      title={t("Chào bạn trở lại.")}
      subtitle={t("Đăng nhập để tiếp tục đến không gian SmartLiving của bạn.")}
      footer={
        <>
          <Link to="/forgot-password">{t("Quên mật khẩu?")}</Link>
          <Link to="/register" className="font-medium text-blue-700 hover:underline">
            {t("Tạo tài khoản chủ trọ")}
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {state.flash && <Alert kind="success">{state.flash}</Alert>}
        <ErrorToast message={formError} />
        <TextField
          label="Email"
          name="email"
          type="email"
          placeholder="ban@example.com"
          autoComplete="email"
          autoFocus={!state.email}
          value={email}
          onChange={(e) => {
            setEmail(e.target.value);
            if (errors.email) setErrors((prev) => ({ ...prev, email: undefined }));
            if (formError) setFormError(undefined);
          }}
          error={errors.email}
        />
        <TextField
          label={t("Mật khẩu")}
          name="password"
          type="password"
          autoComplete="current-password"
          autoFocus={!!state.email}
          value={password}
          onChange={(e) => {
            setPassword(e.target.value);
            if (errors.password) setErrors((prev) => ({ ...prev, password: undefined }));
            if (formError) setFormError(undefined);
          }}
          error={errors.password}
        />
        <SubmitButton busy={busy}>{t("Đăng nhập")}</SubmitButton>
      </form>
      {SHOW_DEMO_ACCOUNTS && (
        <DemoAccounts
          onPick={(demoEmail) => {
            setEmail(demoEmail);
            setPassword(DEMO_PASSWORD);
            setErrors({});
            setFormError(undefined);
          }}
        />
      )}
    </AuthShell>
  );
}
