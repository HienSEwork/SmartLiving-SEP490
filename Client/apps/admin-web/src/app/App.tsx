import { useState, type ReactNode } from "react";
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
  type Role,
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
import { UserProfilePage } from "../features/profile";
import { NotificationCenterPage } from "../features/notification";
import { UserAdminPage } from "../features/administration";
import { LocalServicesHubPage } from "../features/serviceprovider";
import { BusinessProfilePage } from "../features/serviceprovider/presentation/pages/BusinessProfilePage";
import { LocalServiceManagementPage } from "../features/serviceprovider/presentation/pages/LocalServiceManagementPage";
import { LandingPage } from "../pages/LandingPage";
import { DashboardPage } from "./DashboardPage";
import { FeatureFrame } from "./FeatureFrame";
import { canSeeOverview, homeForRole, navForRole } from "./navigation";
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
      <Link to="/local-services" className="inline-block rounded-lg bg-[#146C5C] px-4 py-2 text-sm font-semibold text-white">Quản lý dịch vụ</Link>
    </nav>}
    <BusinessProfilePage />
  </>;
}

function LocalServiceEntry() {
  const { user } = useAuth();
  return user?.role === "PROVIDER" || user?.role === "ADMIN"
    ? <LocalServiceManagementPage /> : <RequireAuth><PortalLayout /></RequireAuth>;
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
          {manages ? <ManagementRoutes groups={groups} role={user?.role} /> : <SelfServiceRoutes role={user?.role} />}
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
      <Route path="*" element={<Navigate to={home} replace />} />
    </Routes>
  );
}

/** Owner and admin screens. A route exists only when the role may see the screen, so typing a hidden URL shows "not found". */
function ManagementRoutes({ groups, role }: { groups: ReturnType<typeof navForRole>; role: Role | undefined }) {
  const pages: Record<string, ReactNode> = {
    "/minihouses": <MiniHouseManagementPage />,
    "/rooms": <RoomManagementPage />,
    "/residents": <ResidentManagementPage />,
    "/occupancy": <OccupancyManagementPage />,
    "/contracts": <ContractManagementPage />,
    "/utility": <UtilityMeterPage />,
    "/billing": <BillingInvoicesPage />,
    "/payments": <PaymentConfirmationPage />,
    "/maintenance": <MaintenanceManagementPage />,
    "/maintenance/history": <MaintenanceHistoryPage />,
    "/technicians": <TechnicianRosterPage />,
    "/ai": <AiDiagnosisPage />,
    "/profile": <UserProfilePage />,
    "/notifications": <NotificationCenterPage />,
    "/account/password": <ChangePasswordPage />,
    "/admin": <UserAdminPage />,
    "/providers": <LocalServicesHubPage initialTab="providers" />,
    "/local-services": <LocalServicesHubPage initialTab="services" />,
  };
  const items = groups.flatMap((group) => group.items.map((item) => ({ group, item })));
  return (
    <Routes>
      <Route path="/dashboard" element={canSeeOverview(role) ? <DashboardPage /> : <Navigate to={homeForRole(role)} replace />} />
      {items.map(({ group, item }) => (
        <Route key={item.to} path={item.to} element={pages[item.to] ?? <FeatureFrame group={group} item={item} />} />
      ))}
      <Route path="/" element={<Navigate to={homeForRole(role)} replace />} />
      <Route path="*" element={<NotFound />} />
    </Routes>
  );
}

function NotFound() {
  const { user } = useAuth();
  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-8">
      <h2 className="text-2xl font-semibold text-slate-900">Không tìm thấy trang</h2>
      <p className="mt-2 text-slate-500">Trang không tồn tại hoặc vai trò của bạn không được truy cập.</p>
      <Link to={homeForRole(user?.role)} className="mt-4 inline-block font-semibold text-blue-700 hover:underline">
        Về trang chính
      </Link>
    </section>
  );
}

