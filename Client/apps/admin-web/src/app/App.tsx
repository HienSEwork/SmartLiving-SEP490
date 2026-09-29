import { NavLink, Route, Routes } from "react-router-dom";
import {
  AuthProvider,
  ChangePasswordPage,
  ForgotPasswordPage,
  LoginPage,
  LogoutButton,
  RedirectIfAuthenticated,
  RegisterPage,
  RequireAuth,
  ResetPasswordPage,
  useAuth,
  VerifyEmailPage,
} from "../features/auth";
import { DashboardPage } from "./DashboardPage";
import { FeatureFrame } from "./FeatureFrame";

const NAV = [
  { to: "/", label: "Overview" },
  { to: "/profile", label: "Profile" },
  { to: "/minihouses", label: "Mini-Houses" },
  { to: "/rooms", label: "Rooms" },
  { to: "/residents", label: "Residents" },
  { to: "/occupancy", label: "Occupancy" },
  { to: "/utility", label: "Utility" },
  { to: "/billing", label: "Billing" },
  { to: "/maintenance", label: "Maintenance" },
  { to: "/technicians", label: "Technicians" },
  { to: "/discovery", label: "Discovery" },
  { to: "/providers", label: "Providers" },
  { to: "/local-services", label: "Local services" },
  { to: "/notifications", label: "Notifications" },
  { to: "/admin", label: "Admin" },
  { to: "/contracts", label: "Contracts" },
  { to: "/payments", label: "Payments" },
  { to: "/ai", label: "AI" },
  { to: "/account/password", label: "Change password" },
];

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
  return (
    <div className="min-h-screen bg-[#f4f7f2] text-slate-800">
      <div className="mx-auto flex max-w-6xl gap-8 px-6 py-8">
        <aside className="hidden w-52 shrink-0 md:block">
          <p className="text-xs font-extrabold tracking-[0.16em] text-forest-700">SMARTLIVING</p>
          <h1 className="mt-1 text-lg font-semibold">Admin Web</h1>
          <nav className="mt-6 grid gap-1 text-sm">
            {NAV.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === "/"}
                className={({ isActive }) =>
                  `rounded-lg px-3 py-1.5 ${isActive ? "bg-forest-900 text-white" : "text-slate-600 hover:bg-white"}`
                }
              >
                {item.label}
              </NavLink>
            ))}
          </nav>
          <div className="mt-6 border-t border-slate-200 pt-4 text-sm">
            <p className="truncate font-medium text-slate-800">{user?.displayName}</p>
            <p className="truncate text-xs text-slate-500">{user?.email}</p>
            <LogoutButton className="mt-3 rounded-lg px-3 py-1.5 text-slate-600 hover:bg-white" />
          </div>
        </aside>
        <main className="min-w-0 flex-1">
          <Routes>
            <Route path="/" element={<DashboardPage />} />
            <Route path="/account/password" element={<ChangePasswordPage />} />
            <Route path="/profile" element={<FeatureFrame code="FE-02" title="Profile" />} />
            <Route path="/minihouses" element={<FeatureFrame code="FE-03" title="Mini-House" />} />
            <Route path="/rooms" element={<FeatureFrame code="FE-04" title="Room" />} />
            <Route path="/residents" element={<FeatureFrame code="FE-05" title="Resident" />} />
            <Route path="/occupancy" element={<FeatureFrame code="FE-06" title="Occupancy" />} />
            <Route path="/utility" element={<FeatureFrame code="FE-07 / FE-08 / FE-09" title="Utility & billing" />} />
            <Route path="/billing" element={<FeatureFrame code="FE-09" title="Billing" />} />
            <Route path="/maintenance" element={<FeatureFrame code="FE-10 … FE-13" title="Maintenance" />} />
            <Route path="/technicians" element={<FeatureFrame code="FE-14" title="Technician" />} />
            <Route path="/discovery" element={<FeatureFrame code="FE-15 / FE-16" title="Maps discovery" />} />
            <Route path="/providers" element={<FeatureFrame code="FE-17" title="Service provider" />} />
            <Route path="/local-services" element={<FeatureFrame code="FE-18" title="Local service" />} />
            <Route path="/notifications" element={<FeatureFrame code="FE-19" title="Notification" />} />
            <Route path="/admin" element={<FeatureFrame code="FE-20" title="Administration" />} />
            <Route path="/ai" element={<FeatureFrame code="FE-21" title="AI diagnosis" />} />
            <Route path="/contracts" element={<FeatureFrame code="FE-22" title="Contract" />} />
            <Route path="/payments" element={<FeatureFrame code="FE-23" title="Monthly payment" />} />
          </Routes>
        </main>
      </div>
    </div>
  );
}
