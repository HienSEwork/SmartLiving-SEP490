import { Link, Route, Routes } from "react-router-dom";
import {
  AuthProvider,
  ChangePasswordPage,
  ForgotPasswordPage,
  LoginPage,
  RedirectIfAuthenticated,
  RegisterPage,
  RequireAuth,
  ResetPasswordPage,
  useAuth,
  VerifyEmailPage,
} from "../features/auth";
import { DashboardPage } from "./DashboardPage";
import { FeatureFrame } from "./FeatureFrame";
import { navForRole } from "./navigation";
import { Sidebar } from "./Sidebar";

export function App() {
  return (
    <AuthProvider>
      <Routes>
        {/* FE-01 public screens */}
        <Route path="/login" element={<RedirectIfAuthenticated><LoginPage /></RedirectIfAuthenticated>} />
        <Route path="/register" element={<RedirectIfAuthenticated><RegisterPage /></RedirectIfAuthenticated>} />
        <Route path="/verify-email" element={<VerifyEmailPage />} />
        <Route path="/forgot-password" element={<RedirectIfAuthenticated><ForgotPasswordPage /></RedirectIfAuthenticated>} />
        <Route path="/reset-password" element={<RedirectIfAuthenticated><ResetPasswordPage /></RedirectIfAuthenticated>} />
        <Route path="/*" element={<RequireAuth><PortalLayout /></RequireAuth>} />
      </Routes>
    </AuthProvider>
  );
}

function PortalLayout() {
  const { user } = useAuth();
  // Only the screens of the user's role get a route, so a hidden item cannot be opened by typing its URL.
  const groups = navForRole(user?.role);
  return (
    <div className="min-h-screen bg-[#f4f7f2] text-slate-800">
      <div className="mx-auto flex max-w-6xl gap-8 px-6 py-8">
        <Sidebar />
        <main className="min-w-0 flex-1">
          <Routes>
            <Route path="/" element={<DashboardPage />} />
            <Route path="/account/password" element={<ChangePasswordPage />} />
            {groups.flatMap((group) =>
              group.items
                .filter((item) => !item.customPage)
                .map((item) => (
                  <Route key={item.to} path={item.to} element={<FeatureFrame group={group} item={item} />} />
                )),
            )}
            <Route path="*" element={<NotFound />} />
          </Routes>
        </main>
      </div>
    </div>
  );
}

function NotFound() {
  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-8">
      <h2 className="text-2xl font-semibold text-slate-900">Page not found</h2>
      <p className="mt-2 text-slate-500">This page does not exist or your role cannot open it.</p>
      <Link to="/" className="mt-4 inline-block font-semibold text-forest-700 hover:underline">Back to overview</Link>
    </section>
  );
}
