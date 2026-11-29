import { useState, type KeyboardEvent, type ReactNode } from "react";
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
import { ResidentHomePage, ResidentManagementPage } from "../features/resident";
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
import { AcceptInvitationPage, TechnicianRosterPage } from "../features/technician";
import { AiDiagnosisPage } from "../features/ai";
import { IdentityReviewsPage, UserProfilePage } from "../features/profile";
import { NewNotificationToaster, NotificationCenterPage } from "../features/notification";
import { UserAdminPage } from "../features/administration";
import { NearbyDiscoveryPage } from "../features/discovery";
import { BusinessProfilePage } from "../features/serviceprovider/presentation/pages/BusinessProfilePage";
import { LocalServiceManagementPage } from "../features/serviceprovider/presentation/pages/LocalServiceManagementPage";
import { ProviderInvitationsPage } from "../features/serviceprovider/presentation/pages/ProviderInvitationsPage";
import { SponsoredServicesPage } from "../features/serviceprovider/presentation/pages/SponsoredServicesPage";
import { LandingPage } from "../pages/LandingPage";
import { DashboardPage } from "./DashboardPage";
import { FeatureFrame } from "./FeatureFrame";
import { canSeeOverview, homeForRole, navForRole } from "./navigation";
import { Sidebar } from "./Sidebar";
import { Topbar } from "./Topbar";
import { t } from "../shared/i18n/language";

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
        {/* FE-14 public screen: an invited technician sets their own password */}
        <Route path="/technician-invite" element={<AcceptInvitationPage />} />

        {/* Protected Portal Routes */}
        <Route path="/*" element={<RequireAuth><PortalLayout /></RequireAuth>} />
      </Routes>
    </AuthProvider>
  );
}

function ProviderHome() {
  const { user } = useAuth();
  return user?.role === "PROVIDER" ? <Navigate to="/provider-profile" replace /> : <LandingPage />;
}

function navigateTabList(event: KeyboardEvent<HTMLElement>) {
  if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return;
  if (!(event.target instanceof HTMLButtonElement) || event.target.getAttribute("role") !== "tab") return;
  const list = event.target.closest('[role="tablist"]');
  if (!list) return;
  const tabs = Array.from(list.querySelectorAll<HTMLButtonElement>('button[role="tab"]:not(:disabled)'));
  const index = tabs.indexOf(event.target);
  if (index < 0) return;
  let next: number;
  switch (event.key) {
    case "ArrowRight": next = (index + 1) % tabs.length; break;
    case "ArrowLeft": next = (index + tabs.length - 1) % tabs.length; break;
    case "Home": next = 0; break;
    case "End": next = tabs.length - 1; break;
    default: return;
  }
  event.preventDefault();
  tabs[next].focus();
  tabs[next].click();
}

function PortalLayout() {
  const { user } = useAuth();
  // Only the screens of the user's role get a route, so a hidden item cannot be opened by typing its URL.
  const groups = navForRole(user?.role);
  const manages = !!user && MANAGEMENT_ROLES.includes(user.role);
  const [menuOpen, setMenuOpen] = useState(false);
  return (
    <div className="workspace min-h-screen text-slate-900 antialiased">
      <Sidebar open={menuOpen} onClose={() => setMenuOpen(false)} />
      <div className="sl-portal-body">
        <Topbar onOpenMenu={() => setMenuOpen(true)} />
        <main className="workspace-content mx-auto max-w-[1440px]" onKeyDown={navigateTabList}>
          {manages ? <ManagementRoutes groups={groups} role={user?.role} /> : <SelfServiceRoutes role={user?.role} />}
        </main>
      </div>
      <NewNotificationToaster />
    </div>
  );
}

/**
 * Residents and technicians see only their own maintenance screens (FE-10, FE-12), service stations their profile
 * and services (FE-17, FE-18); everyone also has their account (FE-01, FE-02, FE-19).
 */
function SelfServiceRoutes({ role }: { role: Role | undefined }) {
  const home = homeForRole(role);
  return (
    <Routes>
      {role === "RESIDENT" && <Route path="/my-home" element={<ResidentHomePage />} />}
      {/* FE-23: residents pay and follow their dues on the payment screen (report a transfer or cash, receipts). */}
      {role === "RESIDENT" && <Route path="/my-bills" element={<PaymentConfirmationPage initialTab="dues" />} />}
      {role === "RESIDENT" && <Route path="/my-payments" element={<PaymentConfirmationPage initialTab="history" />} />}
      {role === "RESIDENT" && <Route path="/my-utilities" element={<ResidentHomePage initialTab="utilities" />} />}
      {role === "RESIDENT" && <Route path="/my-maintenance" element={<ResidentMaintenancePage />} />}
      {role === "RESIDENT" && <Route path="/discovery" element={<NearbyDiscoveryPage />} />}
      {role === "RESIDENT" && <Route path="/ai" element={<AiDiagnosisPage />} />}
      {role === "TECHNICIAN" && <Route path="/my-tasks" element={<TechnicianTasksPage />} />}
      {role === "PROVIDER" && <Route path="/provider-profile" element={<BusinessProfilePage />} />}
      {role === "PROVIDER" && <Route path="/providers" element={<Navigate to="/provider-profile" replace />} />}
      {role === "PROVIDER" && <Route path="/local-services" element={<LocalServiceManagementPage />} />}
      <Route path="/profile" element={<UserProfilePage />} />
      <Route path="/notifications" element={<NotificationCenterPage />} />
      <Route path="/account/password" element={<ChangePasswordPage />} />
      {role === "RESIDENT" && <Route path="/payments" element={<PaymentConfirmationPage />} />}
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
    "/identity-reviews": <IdentityReviewsPage />,
    "/maintenance": <MaintenanceManagementPage />,
    "/maintenance/history": <MaintenanceHistoryPage />,
    "/technicians": <TechnicianRosterPage />,
    "/ai": <AiDiagnosisPage />,
    "/profile": <UserProfilePage />,
    "/notifications": <NotificationCenterPage />,
    "/account/password": <ChangePasswordPage />,
    "/admin": <UserAdminPage />,
    "/providers": <BusinessProfilePage />,
    "/local-services": <LocalServiceManagementPage />,
    "/provider-invitations": <ProviderInvitationsPage />,
    "/sponsored-services": <SponsoredServicesPage />,
  };
  const items = groups.flatMap((group) => group.items.map((item) => ({ group, item })));
  return (
    <Routes>
      <Route path="/dashboard" element={canSeeOverview(role) ? <DashboardPage /> : <Navigate to={homeForRole(role)} replace />} />
      {role === "ADMIN" && <Route path="/provider-profile" element={<Navigate to="/providers" replace />} />}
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
    <section className="workspace-missing">
      <span className="text-sm font-semibold tracking-wider text-brand-700">404</span>
      <h1>{t("Không tìm thấy trang")}</h1>
      <p className="mt-2 text-slate-500">{t("Trang không tồn tại hoặc vai trò của bạn không được truy cập.")}</p>
      <Link to={homeForRole(user?.role)} className="mt-4 inline-block font-semibold text-blue-700 hover:underline">
        {t("Về trang chính")}
      </Link>
    </section>
  );
}

