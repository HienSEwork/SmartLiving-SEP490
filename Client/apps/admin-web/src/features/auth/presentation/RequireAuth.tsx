import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { WEB_PORTAL_ROLES } from "../domain/auth";
import { useAuth } from "./AuthProvider";
import { portalHome } from "../../../shared/ui/PublicChrome";
import { AuthShell } from "./components";
import { FirstPasswordPage } from "./pages/FirstPasswordPage";
import { t } from "../../../shared/i18n/language";

/** Guards portal routes: anonymous users go to Login; unknown roles see a notice. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { status, user, logout } = useAuth();
  const location = useLocation();

  if (status === "loading") {
    return <div className="flex min-h-screen items-center justify-center text-sm text-slate-500">{t("Đang tải…")}</div>;
  }
  if (status === "anonymous" || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  }
  if (!WEB_PORTAL_ROLES.includes(user.role)) {
    return (
      <AuthShell
        title={t("Tài khoản chưa dùng được")}
        subtitle={t("Cổng web dành cho chủ trọ, quản trị viên, cư dân, kỹ thuật viên và nhà cung cấp dịch vụ.")}
      >
        <p className="text-sm text-slate-600">
          {t("Bạn đang đăng nhập bằng")} <b>{user.email}</b>{t(". Tài khoản này chưa dùng được trên cổng web, vui lòng liên hệ quản trị viên.")}
        </p>
        <button
          type="button"
          onClick={() => void logout()}
          className="mt-6 w-full rounded-lg border border-slate-300 px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50"
        >
          {t("Đăng xuất")}
        </button>
      </AuthShell>
    );
  }
  if (user.mustChangePassword) {
    return <FirstPasswordPage />;
  }
  return <>{children}</>;
}

/** Keeps signed-in users away from the public auth screens. */
export function RedirectIfAuthenticated({ children }: { children: ReactNode }) {
  const { status, user } = useAuth();
  if (status === "loading") return null;
  return status === "authenticated" && user ? <Navigate to={portalHome(user.role)} replace /> : <>{children}</>;
}
