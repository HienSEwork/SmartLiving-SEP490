import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useState } from "react";
import { BadgeCheck, ScrollText, Users } from "lucide-react";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import { Toast } from "../components/AdminUi";
import { AuditTab } from "../components/AuditTab";
import { ReviewsTab } from "../components/ReviewsTab";
import { UsersTab } from "../components/UsersTab";
import { t } from "../../../../shared/i18n/language";

type Tab = "users" | "reviews" | "audit";

const TABS: { id: Tab; label: string; icon: typeof Users }[] = [
  { id: "users", label: t("Người dùng"), icon: Users },
  { id: "reviews", label: t("Duyệt hồ sơ"), icon: BadgeCheck },
  { id: "audit", label: t("Nhật ký hệ thống"), icon: ScrollText },
];

/** FE-20 System Administration (UC-92 … UC-96). Route is admin-only (AdminRoute in App.tsx). */
export function UserAdminPage() {
  const [tab, setTab] = useState<Tab>("users");
  const [toast, setToast] = useState<string | null>(null);
  const [pending, setPending] = useState<number | null>(null);
  const clearToast = useCallback(() => setToast(null), []);
  const { getAccessToken } = useAuth();

  // The badge shows how many files wait for review as soon as the page opens, whichever tab is shown;
  // the Reviews tab keeps it up to date after each decision.
  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const token = await getAccessToken();
        if (!token) return;
        const count = await userAdminApi.countPendingReviews(token);
        if (!cancelled) setPending(count);
      } catch {
        // the badge is only a hint; the tab still loads its own list
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [getAccessToken]);

  return (
    <div className="space-y-6">
      <WorkspaceHeading title={t("Quản trị hệ thống")} description={t("Quản lý tài khoản, duyệt hồ sơ và theo dõi nhật ký thao tác trên hệ thống.")} />

      <div role="tablist" aria-label={t("Quản trị hệ thống")} className="flex flex-wrap gap-2">
        {TABS.map(({ id, label, icon: Icon }) => (
          <button
            key={id}
            type="button"
            role="tab"
            aria-selected={tab === id}
            onClick={() => setTab(id)}
            className={`inline-flex items-center gap-2 rounded-lg px-3 py-2.5 text-sm font-semibold transition-colors ${
              tab === id ? "bg-blue-100 text-blue-800" : "text-slate-600 hover:bg-slate-100"
            }`}
          >
            <Icon className="h-4 w-4" aria-hidden="true" />
            {label}
            {id === "reviews" && pending !== null && pending > 0 && (
              <span className="rounded-full bg-blue-600 px-1.5 py-0.5 text-[11px] font-bold leading-none text-white">{pending}</span>
            )}
          </button>
        ))}
      </div>

      <div role="tabpanel">
        {tab === "users" && <UsersTab onDone={setToast} />}
        {tab === "reviews" && <ReviewsTab onDone={setToast} onCount={setPending} />}
        {tab === "audit" && <AuditTab />}
      </div>

      {toast && <Toast message={toast} onDone={clearToast} />}
    </div>
  );
}
