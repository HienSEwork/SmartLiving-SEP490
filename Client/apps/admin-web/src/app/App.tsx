import { Link, Navigate, Route, Routes } from "react-router-dom";
import {
  AuthProvider,
  ChangePasswordPage,
  ForgotPasswordPage,
  LoginPage,
  MANAGEMENT_ROLES,
  RedirectIfAuthenticated,
  RegisterPage,
  RequireAuth,
  ResetPasswordPage,
  useAuth,
  VerifyEmailPage,
} from "../features/auth";
import { MiniHouseManagementPage, PropertiesPage } from "../features/minihouse";
import { RoomManagementPage } from "../features/room";
import { ResidentManagementPage } from "../features/resident";
import { OccupancyManagementPage } from "../features/occupancy";
import { ContractManagementPage } from "../features/contract";
import { UtilityMeterPage } from "../features/utility";
import { BillingInvoicesPage } from "../features/billing";
import { PaymentConfirmationPage } from "../features/payment";
import {
  MaintenanceHistoryPage,
  MaintenanceManagementPage,
  ResidentMaintenancePage,
  TechnicianTasksPage,
} from "../features/maintenance";
import { TechnicianRosterPage } from "../features/technician";
import { AiDiagnosisPage } from "../features/ai";
import { UserProfilePage } from "../features/profile";
import { NotificationCenterPage } from "../features/notification";
import { UserAdminPage } from "../features/administration";
import { NearbyDiscoveryPage } from "../features/discovery";
import { LocalServicesHubPage } from "../features/serviceprovider";
import { BusinessProfilePage } from "../features/serviceprovider/presentation/pages/BusinessProfilePage";
import { LocalServiceManagementPage } from "../features/serviceprovider/presentation/pages/LocalServiceManagementPage";
import { LandingPage } from "../pages/LandingPage";
import { DashboardPage } from "./DashboardPage";
import { FeatureFrame } from "./FeatureFrame";
import { navForRole } from "./navigation";
import { Sidebar } from "./Sidebar";

export function App() {
  return (
    <AuthProvider>
      <Routes>
        {/* Public Landing Page for guests */}
        <Route path="/" element={<ProviderHome />} />

        {/* Public Property Discovery Catalog */}
        <Route path="/properties" element={<PropertiesPage />} />

        {/* FE-01 public screens */}
        <Route path="/login" element={<RedirectIfAuthenticated><LoginPage /></RedirectIfAuthenticated>} />
        <Route path="/register" element={<RedirectIfAuthenticated><RegisterPage /></RedirectIfAuthenticated>} />
        <Route path="/verify-email" element={<VerifyEmailPage />} />
        <Route path="/forgot-password" element={<RedirectIfAuthenticated><ForgotPasswordPage /></RedirectIfAuthenticated>} />
        <Route path="/reset-password" element={<RedirectIfAuthenticated><ResetPasswordPage /></RedirectIfAuthenticated>} />

        {/* Protected Portal Routes */}
        <Route path="/provider-profile" element={<ProviderProfileEntry />} />
        <Route path="/providers" element={<ProviderEntry />} />
        <Route path="/local-services" element={<LocalServiceEntry />} />
        <Route path="/*" element={<RequireAuth><PortalLayout /></RequireAuth>} />
      </Routes>
    </AuthProvider>
  );
}

function ProviderHome() {
  const { user } = useAuth();
  return user?.role === "PROVIDER" ? <Navigate to="/provider-profile" replace /> : <LandingPage />;
}

function ProviderEntry() {
  const { user } = useAuth();
  return user?.role === "PROVIDER" || user?.role === "ADMIN"
    ? <ProviderProfileEntry /> : <RequireAuth><PortalLayout /></RequireAuth>;
}

function ProviderProfileEntry() {
  const { user } = useAuth();
  return <>
    {(user?.role === "PROVIDER" || user?.role === "ADMIN") && <nav aria-label="Quản lý nhà cung cấp" className="bg-[#F3F7F5] px-4 pt-5 text-center">
      <Link to="/local-services" className="inline-block rounded-lg bg-[#146C5C] px-4 py-2 text-sm font-semibold text-white">Quản lý dịch vụ (FE-18)</Link>
    </nav>}
    <BusinessProfilePage />
  </>;
}

function LocalServiceEntry() {
  const { user } = useAuth();
  return user?.role === "PROVIDER" || user?.role === "ADMIN"
    ? <LocalServiceManagementPage /> : <RequireAuth><PortalLayout /></RequireAuth>;
}

function AdminRoute({ children }: { children: React.ReactNode }) {
  const { user, applySession } = useAuth();

  // If user is not ADMIN, show an informative role guard screen with an instant switch for testing
  if (user?.role !== "ADMIN") {
    return (
      <section className="mx-auto my-12 max-w-xl rounded-3xl border border-[#E1E9E6] bg-white p-8 text-center shadow-card">
        <div className="mx-auto mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-amber-50 text-amber-500">
          <svg className="h-7 w-7" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <path d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
          </svg>
        </div>
        <h2 className="text-xl font-bold text-[#102A43]">Yêu cầu quyền Quản trị viên (Admin)</h2>
        <p className="mt-2 text-sm leading-relaxed text-[#60758A]">
          Dashboard chỉ khả dụng cho tài khoản có vai trò <b>ADMIN</b>. Tài khoản hiện tại của bạn là{" "}
          <span className="font-semibold text-[#102A43]">{user?.email}</span> (Vai trò:{" "}
          <span className="inline-block rounded-full bg-[#DDF5EA] px-2 py-0.5 text-xs font-bold text-[#18B878]">
            {user?.role}
          </span>).
        </p>

        <div className="mt-6 flex flex-wrap justify-center gap-3">
          <Link
            to="/minihouses"
            className="rounded-full bg-[#18B878] px-5 py-2.5 text-xs font-bold text-white shadow transition-all hover:bg-[#15a26a]"
          >
            Đến Không gian Quản lý của bạn
          </Link>
          <Link
            to="/"
            className="rounded-full border border-[#D5E5DD] bg-white px-5 py-2.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
          >
            Về Trang chủ
          </Link>
          {/* Quick switch helper for development/testing */}
          <button
            type="button"
            onClick={() => {
              applySession({
                accessToken: "dev-admin-token",
                accessTokenExpiresAt: new Date(Date.now() + 86400000).toISOString(),
                refreshToken: "dev-admin-refresh",
                refreshTokenExpiresAt: new Date(Date.now() + 86400000 * 30).toISOString(),
                user: {
                  id: "20000000-0000-0000-0000-000000000001",
                  email: "admin@smartliving.local",
                  displayName: "Quản trị viên SmartLiving",
                  phone: "0900000001",
                  role: "ADMIN",
                  status: "ACTIVE",
                },
              });
            }}
            className="rounded-full border border-dashed border-[#18B878] bg-[#DDF5EA]/50 px-4 py-2.5 text-xs font-bold text-[#18B878] hover:bg-[#DDF5EA]"
          >
            ⚡ Chuyển sang quyền Admin Demo
          </button>
        </div>
      </section>
    );
  }

  return <>{children}</>;
}

function PortalLayout() {
  const { user } = useAuth();
  // Only the screens of the user's role get a route, so a hidden item cannot be opened by typing its URL.
  const groups = navForRole(user?.role);
  const manages = !!user && MANAGEMENT_ROLES.includes(user.role);
  return (
    <div className="min-h-screen bg-[#F4F8F6] text-[#102A43] antialiased">
      <div className="mx-auto flex max-w-[1600px] gap-6 p-4 sm:p-5 lg:p-6">
        <Sidebar />
        <main className="min-w-0 flex-1 pb-10">
          {manages ? <ManagementRoutes groups={groups} /> : <SelfServiceRoutes role={user?.role} />}
        </main>
      </div>
    </div>
  );
}

/** Residents and technicians see only their own maintenance screens (FE-10, FE-12) plus their account (FE-01, FE-02, FE-19). */
function SelfServiceRoutes({ role }: { role: string | undefined }) {
  const home = role === "TECHNICIAN" ? "/my-tasks" : "/my-maintenance";
  return (
    <Routes>
      {role === "RESIDENT" && <Route path="/my-maintenance" element={<ResidentMaintenancePage />} />}
      {role === "TECHNICIAN" && <Route path="/my-tasks" element={<TechnicianTasksPage />} />}
      <Route path="/profile" element={<UserProfilePage />} />
      <Route path="/notifications" element={<NotificationCenterPage />} />
      <Route path="/account/password" element={<ChangePasswordPage />} />
      {role === "RESIDENT" && <Route path="/payments" element={<PaymentConfirmationPage />} />}
      <Route path="*" element={<Navigate to={home} replace />} />
    </Routes>
  );
}

function ManagementRoutes({ groups }: { groups: ReturnType<typeof navForRole> }) {
  return (
    <Routes>
      {/* Admin-only Dashboard */}
      <Route
        path="/dashboard"
        element={
          <AdminRoute>
            <DashboardPage />
          </AdminRoute>
        }
      />
      {/* FE-03 Mini-Houses & FE-04 Rooms Management */}
      <Route path="/minihouses" element={<MiniHouseManagementPage />} />
      <Route path="/rooms" element={<RoomManagementPage />} />

      {/* FE-05 Residents, FE-06 Occupancy & FE-22 Rental Contracts */}
      <Route path="/residents" element={<ResidentManagementPage />} />
      <Route path="/occupancy" element={<OccupancyManagementPage />} />
      <Route path="/contracts" element={<ContractManagementPage />} />

      {/* FE-07/FE-08 Utility, FE-09 Billing & FE-23 Payments */}
      <Route path="/utility" element={<UtilityMeterPage />} />
      <Route path="/billing" element={<BillingInvoicesPage />} />
      <Route path="/payments" element={<PaymentConfirmationPage />} />

      {/* FE-10...13 Maintenance, FE-14 Technicians & FE-21 AI Diagnosis */}
      <Route path="/maintenance" element={<MaintenanceManagementPage />} />
      <Route path="/maintenance/history" element={<MaintenanceHistoryPage />} />
      <Route path="/technicians" element={<TechnicianRosterPage />} />
      <Route path="/ai" element={<AiDiagnosisPage />} />

      {/* FE-02 Profile & FE-19 Notifications */}
      <Route path="/profile" element={<UserProfilePage />} />
      <Route path="/notifications" element={<NotificationCenterPage />} />

      {/* FE-20 User Administration (Admin Only) */}
      <Route
        path="/admin"
        element={
          <AdminRoute>
            <UserAdminPage />
          </AdminRoute>
        }
      />

      {/* FE-15 & FE-16 Nearby Discovery */}
      <Route path="/discovery" element={<NearbyDiscoveryPage />} />

      {/* FE-17 Service Providers & FE-18 Local Services */}
      <Route path="/providers" element={<LocalServicesHubPage initialTab="providers" />} />
      <Route path="/local-services" element={<LocalServicesHubPage initialTab="services" />} />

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
  );
}

function NotFound() {
  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-8">
      <h2 className="text-2xl font-semibold text-slate-900">Page not found</h2>
      <p className="mt-2 text-slate-500">This page does not exist or your role cannot open it.</p>
      <Link to="/dashboard" className="mt-4 inline-block font-semibold text-forest-700 hover:underline">
        Back to Dashboard
      </Link>
    </section>
  );
}

