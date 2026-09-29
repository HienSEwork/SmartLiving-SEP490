import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { WEB_PORTAL_ROLES } from "../domain/auth";
import { useAuth } from "./AuthProvider";
import { AuthShell } from "./components";

/** Guards portal routes: anonymous users go to Login; roles served by the mobile app see a notice. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { status, user, logout } = useAuth();
  const location = useLocation();

  if (status === "loading") {
    return <div className="flex min-h-screen items-center justify-center text-sm text-slate-500">Loading…</div>;
  }
  if (status === "anonymous" || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  }
  if (!WEB_PORTAL_ROLES.includes(user.role)) {
    return (
      <AuthShell
        title="Use the SmartLiving mobile app"
        subtitle="The web portal is for Property Owners and Administrators."
      >
        <p className="text-sm text-slate-600">
          You are signed in as <b>{user.email}</b>. Residents, technicians and local service providers use the
          SmartLiving mobile app.
        </p>
        <button
          type="button"
          onClick={() => void logout()}
          className="mt-6 w-full rounded-lg border border-slate-300 px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50"
        >
          Log out
        </button>
      </AuthShell>
    );
  }
  return <>{children}</>;
}

/** Keeps signed-in users away from the public auth screens. */
export function RedirectIfAuthenticated({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  if (status === "loading") return null;
  return status === "authenticated" ? <Navigate to="/" replace /> : <>{children}</>;
}
