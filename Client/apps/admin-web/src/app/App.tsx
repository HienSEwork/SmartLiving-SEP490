import { useState } from "react";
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
import { MiniHouseManagementPage } from "../features/minihouse";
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
import { IdentityReviewsPage, UserProfilePage } from "../features/profile";
import { NewNotificationToaster, NotificationCenterPage } from "../features/notification";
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
import { Topbar } from "./Topbar";

export function App() {
  return (
    <AuthProvider>
      <Routes>
        {/* Public company landing page for property owners; the public room catalogue is retired */}
        <Route path="/" element={<ProviderHome />} />
        <Route path="/properties/*" element={<Navigate to="/" replace />} />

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

/** Administrator-only screens; other roles get an explanation instead of a blank page. */
function AdminRoute({ children }: { children: React.ReactNode }) {
  const { user } = useAuth();
  if (user?.role === "ADMIN") return <>{children}</>;
  return (
    <section className="mx-auto my-12 max-w-xl rounded-2xl border border-slate-200 bg-white p-8 text-center shadow-sm">
      <h2 className="text-xl font-bold text-slate-900">Chức năng dành cho quản trị viên</h2>
      <p className="mt-2 text-sm leading-relaxed text-slate-500">
        Tài khoản <b className="text-slate-800">{user?.email}</b> không có quyền mở trang này. Hãy đăng nhập bằng tài khoản quản trị viên nếu bạn cần dùng chức năng này.
      </p>
      <Link to="/dashboard" className="mt-6 inline-block rounded-lg bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-700">
        Về trang Tổng quan
      </Link>
    </section>
  );
}

function PortalLayout() {
  const { user } = useAuth();
  // Only the screens of the user's role get a route, so a hidden item cannot be opened by typing its URL.
  const groups = navForRole(user?.role);
  const manages = !!user && MANAGEMENT_ROLES.includes(user.role);
  const [menuOpen, setMenuOpen] = useState(false);
  return (
    <div className="min-h-screen bg-slate-50 text-slate-900 antialiased">
      <Sidebar open={menuOpen} onClose={() => setMenuOpen(false)} />
      <div className="lg:pl-[260px]">
        <Topbar onOpenMenu={() => setMenuOpen(true)} />
        <main className="mx-auto max-w-[1440px] p-4 pb-12 sm:p-6">
          {manages ? <ManagementRoutes groups={groups} /> : <SelfServiceRoutes role={user?.role} />}
        </main>
      </div>
      <NewNotificationToaster />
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
      {/* Overview dashboard of owners and admins */}
      <Route path="/dashboard" element={<DashboardPage />} />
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
      <Route path="/identity-reviews" element={<IdentityReviewsPage />} />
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
      <h2 className="text-2xl font-semibold text-slate-900">Không tìm thấy trang</h2>
      <p className="mt-2 text-slate-500">Trang không tồn tại hoặc vai trò của bạn không được truy cập.</p>
      <Link to="/dashboard" className="mt-4 inline-block font-semibold text-blue-700 hover:underline">
        Về trang Tổng quan
      </Link>
    </section>
  );
}

