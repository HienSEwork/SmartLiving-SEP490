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
      fullName: required(form.fullName, "full name"),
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
      title="Create an account"
      subtitle="Register as a Property Owner. We will email you a verification code."
      footer={
        <>
          Already have an account?{" "}
          <Link to="/login" className="font-medium text-forest-700 hover:underline">
            Log in
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={onSubmit} noValidate>
        {formError && <Alert>{formError}</Alert>}
        <TextField label="Full name" name="fullName" autoComplete="name" value={form.fullName}
          onChange={set("fullName")} error={errors.fullName} />
        <TextField label="Email" name="email" type="email" autoComplete="email" value={form.email}
          onChange={set("email")} error={errors.email} />
        <TextField label="Phone (optional)" name="phone" type="tel" autoComplete="tel" value={form.phone}
          onChange={set("phone")} error={errors.phone} />
        <TextField label="Password" name="password" type="password" autoComplete="new-password" value={form.password}
          onChange={set("password")} error={errors.password}
          hint="At least 8 characters, including letters and numbers." />
        <TextField label="Confirm password" name="confirmPassword" type="password" autoComplete="new-password"
          value={form.confirmPassword} onChange={set("confirmPassword")} error={errors.confirmPassword} />
        <SubmitButton busy={busy}>Register</SubmitButton>
      </form>
    </AuthShell>
  );
}
