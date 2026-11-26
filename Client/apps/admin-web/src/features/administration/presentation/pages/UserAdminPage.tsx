import { useCallback, useEffect, useState } from "react";
import { BadgeCheck, ScrollText, Users } from "lucide-react";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import { Toast } from "../components/AdminUi";
import { AuditTab } from "../components/AuditTab";
import { ReviewsTab } from "../components/ReviewsTab";
import { UsersTab } from "../components/UsersTab";

type Tab = "users" | "reviews" | "audit";

const TABS: { id: Tab; label: string; icon: typeof Users }[] = [
  { id: "users", label: "Người dùng", icon: Users },
  { id: "reviews", label: "Duyệt hồ sơ", icon: BadgeCheck },
  { id: "audit", label: "Nhật ký hệ thống", icon: ScrollText },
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
      <header>
        <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">Quản trị hệ thống</h1>
        <p className="mt-1 text-sm text-slate-500">
          Quản lý tài khoản và vai trò, duyệt hồ sơ nhà trọ và trạm dịch vụ, tra cứu nhật ký thao tác nhạy cảm.
        </p>
      </header>

      <div role="tablist" aria-label="Quản trị hệ thống" className="flex gap-1 overflow-x-auto border-b border-slate-200">
        {TABS.map(({ id, label, icon: Icon }) => (
          <button
            key={id}
            type="button"
            role="tab"
            aria-selected={tab === id}
            onClick={() => setTab(id)}
            className={`-mb-px inline-flex items-center gap-2 whitespace-nowrap border-b-2 px-4 py-3 text-sm font-semibold transition-colors ${
              tab === id ? "border-blue-600 text-blue-700" : "border-transparent text-slate-500 hover:text-slate-800"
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
