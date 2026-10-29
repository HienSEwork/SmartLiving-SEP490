import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { WEB_PORTAL_ROLES } from "../domain/auth";
import { useAuth } from "./AuthProvider";
import { portalHome } from "../../../shared/ui/PublicChrome";
import { AuthShell } from "./components";

/** Guards portal routes: anonymous users go to Login; roles served by the mobile app see a notice. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { status, user, logout } = useAuth();
  const location = useLocation();

  if (status === "loading") {
    return <div className="flex min-h-screen items-center justify-center text-sm text-slate-500">Đang tải…</div>;
  }
  if (status === "anonymous" || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  }
  if (!WEB_PORTAL_ROLES.includes(user.role)) {
    return (
      <AuthShell
        title="Vui lòng dùng ứng dụng SmartLiving trên điện thoại"
        subtitle="Cổng web dành cho chủ trọ, quản trị viên, cư dân, kỹ thuật viên và trạm dịch vụ."
      >
        <p className="text-sm text-slate-600">
          Bạn đang đăng nhập bằng <b>{user.email}</b>. Tài khoản này chưa dùng được trên cổng web, vui lòng
          dùng ứng dụng SmartLiving trên điện thoại.
        </p>
        <button
          type="button"
          onClick={() => void logout()}
          className="mt-6 w-full rounded-lg border border-slate-300 px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50"
        >
          Đăng xuất
        </button>
      </AuthShell>
    );
  }
  return <>{children}</>;
}

/** Keeps signed-in users away from the public auth screens. */
export function RedirectIfAuthenticated({ children }: { children: ReactNode }) {
  const { status, user } = useAuth();
  if (status === "loading") return null;
  return status === "authenticated" && user ? <Navigate to={portalHome(user.role)} replace /> : <>{children}</>;
}
