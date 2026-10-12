// Public API of the auth feature. Other features import only from here.
export { AuthProvider, useAuth } from "./presentation/AuthProvider";
export { RequireAuth, RedirectIfAuthenticated } from "./presentation/RequireAuth";
export { LogoutButton } from "./presentation/LogoutButton";
export { LoginPage } from "./presentation/pages/LoginPage";
export { RegisterPage } from "./presentation/pages/RegisterPage";
export { VerifyEmailPage } from "./presentation/pages/VerifyEmailPage";
export { ForgotPasswordPage } from "./presentation/pages/ForgotPasswordPage";
export { ResetPasswordPage } from "./presentation/pages/ResetPasswordPage";
export { ChangePasswordPage } from "./presentation/pages/ChangePasswordPage";
export type { AuthUser, Role, Session } from "./domain/auth";
export { MANAGEMENT_ROLES } from "./domain/auth";
