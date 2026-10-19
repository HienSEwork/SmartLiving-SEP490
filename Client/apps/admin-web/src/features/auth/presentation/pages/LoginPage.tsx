import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { authApi } from "../../data/authApi";
import { AuthError } from "../../domain/auth";
import { errorMessage, useAuth } from "../AuthProvider";
import { Alert, AuthShell, SubmitButton, TextField } from "../components";
import { hasErrors, required, validateEmail, type FieldErrors } from "../validators";

interface LocationState {
  from?: string;
  flash?: string;
  email?: string;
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
    const next = { email: validateEmail(email), password: required(password, "password") };
    setErrors(next);
    setFormError(undefined);
    if (hasErrors(next)) return;

    setBusy(true);
    try {
      await login(email.trim(), password);
      navigate(state.from ?? "/", { replace: true });
    } catch (error) {
      if (error instanceof AuthError && error.code === "EMAIL_NOT_VERIFIED") {
        // UC-02 A3: send a fresh code and continue on Verify Email.
        await authApi.sendOtp(email.trim(), "EMAIL_VERIFICATION").catch(() => undefined);
        navigate("/verify-email", { state: { email: email.trim(), flash: error.message } });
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
      title="Log in"
      subtitle="Property Owner and Administrator portal"
      footer={
        <>
          New property owner?{" "}
          <Link to="/register" className="font-medium text-forest-700 hover:underline">
            Create an account
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {state.flash && <Alert kind="success">{state.flash}</Alert>}
        {formError && <Alert>{formError}</Alert>}
        <TextField
          label="Email"
          name="email"
          type="email"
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
          label="Password"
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
        <div className="flex items-center justify-between text-sm">
          <Link to="/forgot-password" className="ml-auto font-medium text-forest-700 hover:underline">
            Forgot password?
          </Link>
        </div>
        <SubmitButton busy={busy}>Log in</SubmitButton>
      </form>
    </AuthShell>
  );
}
