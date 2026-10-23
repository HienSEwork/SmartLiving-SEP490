import { useState } from "react";
import { Link, NavLink } from "react-router-dom";
import { LogoutButton, MANAGEMENT_ROLES, useAuth } from "../features/auth";
import { useUnreadNotificationCount } from "../features/notification";
import { BrandMark } from "../shared/ui/PublicChrome";
import { navForRole, type NavGroupId } from "./navigation";

function ItemIcon({ to, group }: { to: string; group: NavGroupId }) {
  const iconProps = {
    className: "h-4 w-4 shrink-0",
    viewBox: "0 0 24 24",
    fill: "none",
    stroke: "currentColor",
    strokeWidth: 1.8,
    strokeLinecap: "round" as const,
    strokeLinejoin: "round" as const,
  };

  switch (to) {
    // Account & Users
    case "/profile":
      return (
        <svg {...iconProps}>
          <path d="M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2" />
          <circle cx="12" cy="7" r="4" />
        </svg>
      );
    case "/account/password":
      return (
        <svg {...iconProps}>
          <circle cx="12" cy="12" r="10" />
          <polyline points="12 6 12 12 16 14" />
        </svg>
      );
    case "/notifications":
      return (
        <svg {...iconProps}>
          <path d="M18 8A6 6 0 006 8c0 7-3 9-3 9h18s-3-2-3-9" />
          <path d="M13.73 21a2 2 0 01-3.46 0" />
        </svg>
      );
    case "/admin":
      return (
        <svg {...iconProps}>
          <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
        </svg>
      );

    // Property Management
    case "/minihouses":
      return (
        <svg {...iconProps}>
          <path d="M3 21h18M5 21V7l8-4 6 3v15M9 10h2m-2 4h2m4-4h2m-2 4h2" />
        </svg>
      );
    case "/rooms":
      return (
        <svg {...iconProps}>
          <rect x="4" y="3" width="16" height="18" rx="2" />
          <circle cx="8" cy="12" r="1" />
        </svg>
      );
    case "/residents":
      return (
        <svg {...iconProps}>
          <path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
          <circle cx="9" cy="7" r="4" />
          <path d="M23 21v-2a4 4 0 00-3-3.87" />
          <path d="M16 3.13a4 4 0 010 7.75" />
        </svg>
      );
    case "/occupancy":
      return (
        <svg {...iconProps}>
          <circle cx="12" cy="12" r="10" />
          <polygon points="16.24 7.76 14.12 14.12 7.76 16.24 9.88 9.88 16.24 7.76" />
        </svg>
      );
    case "/contracts":
      return (
        <svg {...iconProps}>
          <path d="M14 2H6a2 2 0 00-2 2v16a2 2 0 002 2h12a2 2 0 002-2V8z" />
          <polyline points="14 2 14 8 20 8" />
          <line x1="16" y1="13" x2="8" y2="13" />
          <line x1="16" y1="17" x2="8" y2="17" />
        </svg>
      );

    // Utilities & Billing
    case "/utility":
      return (
        <svg {...iconProps}>
          <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
        </svg>
      );
    case "/billing":
      return (
        <svg {...iconProps}>
          <rect x="2" y="5" width="20" height="14" rx="2" />
          <line x1="2" y1="10" x2="22" y2="10" />
        </svg>
      );
    case "/payments":
      return (
        <svg {...iconProps}>
          <rect x="1" y="4" width="22" height="16" rx="2" ry="2" />
          <line x1="1" y1="10" x2="23" y2="10" />
        </svg>
      );

    // Maintenance & AI
    case "/maintenance":
      return (
        <svg {...iconProps}>
          <path d="M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4 2.6-2.6z" />
        </svg>
      );
    case "/maintenance/history":
      return (
        <svg {...iconProps}>
          <path d="M3 12a9 9 0 109-9 9.75 9.75 0 00-6.74 2.74L3 8" />
          <path d="M3 3v5h5" />
          <path d="M12 7v5l4 2" />
        </svg>
      );
    case "/my-maintenance":
      return (
        <svg {...iconProps}>
          <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
          <path d="M14.5 10.5a2.5 2.5 0 00-3.4 3.4L8 17l1 1 3.1-3.1a2.5 2.5 0 003.4-3.4l-1.3 1.3-1.2-.3-.3-1.2 1.3-1.3z" />
        </svg>
      );
    case "/my-tasks":
      return (
        <svg {...iconProps}>
          <path d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2" />
          <rect x="9" y="3" width="6" height="4" rx="1" />
          <path d="M9 14l2 2 4-4" />
        </svg>
      );
    case "/technicians":
      return (
        <svg {...iconProps}>
          <path d="M20 21v-2a4 4 0 00-3-3.87" />
          <path d="M4 21v-2a4 4 0 013-3.87" />
          <circle cx="12" cy="7" r="4" />
        </svg>
      );
    case "/ai":
      return (
        <svg {...iconProps}>
          <path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4M4.93 19.07l2.83-2.83M16.24 7.76l2.83-2.83" />
        </svg>
      );

    // External Services
    case "/discovery":
      return (
        <svg {...iconProps}>
          <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
          <circle cx="12" cy="10" r="3" />
        </svg>
      );
    case "/providers":
      return (
        <svg {...iconProps}>
          <path d="M3 9l9-7 9 7v11a2 2 0 01-2 2H5a2 2 0 01-2-2z" />
          <polyline points="9 22 9 12 15 12 15 22" />
        </svg>
      );
    case "/local-services":
      return (
        <svg {...iconProps}>
          <circle cx="9" cy="21" r="1" />
          <circle cx="20" cy="21" r="1" />
          <path d="M1 1h4l2.68 13.39a2 2 0 002 1.61h9.72a2 2 0 002-1.61L23 6H6" />
        </svg>
      );

    default:
      return (
        <svg {...iconProps}>
          <circle cx="12" cy="12" r="9" />
        </svg>
      );
  }
}

export const ROLE_LABEL: Record<string, string> = {
  OWNER: "Chủ trọ",
  ADMIN: "Quản trị viên",
  RESIDENT: "Cư dân",
  TECHNICIAN: "Kỹ thuật viên",
  PROVIDER: "Nhà cung cấp",
};

/** Portal sidebar: fixed on large screens, a slide-in drawer below `lg` (opened from the top bar). */
export function Sidebar({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { user } = useAuth();
  const groups = navForRole(user?.role);
  const unreadNotifications = useUnreadNotificationCount();
  const [collapsedGroups, setCollapsedGroups] = useState<Partial<Record<NavGroupId, boolean>>>({});

  const toggleGroup = (id: NavGroupId) => setCollapsedGroups((prev) => ({ ...prev, [id]: !prev[id] }));

  const navItemClass = ({ isActive }: { isActive: boolean }) =>
    `relative flex items-center gap-2.5 rounded-lg px-3 py-2 text-[13px] transition-colors ${
      isActive
        ? "bg-white/10 font-semibold text-white before:absolute before:inset-y-1.5 before:left-0 before:w-[3px] before:rounded-full before:bg-blue-400"
        : "font-medium text-slate-400 hover:bg-white/5 hover:text-white"
    }`;

  const initials = (user?.displayName ?? "SL").split(" ").filter(Boolean).slice(-2).map((w) => w[0]).join("").toUpperCase();

  return (
    <>
      {open && <div className="fixed inset-0 z-40 bg-slate-900/50 lg:hidden" onClick={onClose} aria-hidden="true" />}
      <aside
        className={`fixed inset-y-0 left-0 z-50 flex w-[260px] select-none flex-col bg-[#0B1B3F] text-slate-300 transition-transform lg:translate-x-0 ${
          open ? "translate-x-0" : "-translate-x-full"
        }`}
      >
        <div className="flex h-16 shrink-0 items-center gap-2.5 border-b border-white/10 px-5">
          <Link to="/" className="flex items-center gap-2.5" onClick={onClose}>
            <BrandMark />
            <span>
              <span className="block text-base font-extrabold leading-tight tracking-tight text-white">SmartLiving</span>
              <span className="block text-[10px] font-semibold uppercase tracking-[0.14em] text-slate-400">Cổng chủ trọ</span>
            </span>
          </Link>
          <button type="button" onClick={onClose} className="ml-auto rounded-lg p-1.5 text-slate-400 hover:bg-white/10 hover:text-white lg:hidden" aria-label="Đóng menu">
            <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
              <path d="M6 6l12 12M18 6L6 18" />
            </svg>
          </button>
        </div>

        <nav className="flex-1 space-y-5 overflow-y-auto px-3 py-4 [scrollbar-color:#334155_transparent]" aria-label="Điều hướng chính" onClick={onClose}>
          {user && MANAGEMENT_ROLES.includes(user.role) && (
            <NavLink to="/dashboard" end className={navItemClass}>
              <svg className="h-4 w-4 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <rect x="3" y="3" width="7" height="9" rx="1.5" />
                <rect x="14" y="3" width="7" height="5" rx="1.5" />
                <rect x="14" y="12" width="7" height="9" rx="1.5" />
                <rect x="3" y="16" width="7" height="5" rx="1.5" />
              </svg>
              <span>Tổng quan</span>
            </NavLink>
          )}

          {groups.map((group) => {
            const isCollapsed = !!collapsedGroups[group.id];
            return (
              <div key={group.id}>
                <button
                  type="button"
                  onClick={(e) => {
                    e.stopPropagation();
                    toggleGroup(group.id);
                  }}
                  aria-expanded={!isCollapsed}
                  className="flex w-full items-center justify-between px-3 pb-1.5 text-[10.5px] font-bold uppercase tracking-[0.14em] text-slate-500 transition-colors hover:text-slate-300"
                >
                  <span>{group.title}</span>
                  <svg className={`h-3 w-3 shrink-0 transition-transform ${isCollapsed ? "-rotate-90" : ""}`} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true">
                    <polyline points="6 9 12 15 18 9" />
                  </svg>
                </button>
                {!isCollapsed && (
                  <div className="space-y-0.5">
                    {group.items.map((item) => (
                      <NavLink key={item.to} to={item.to} end className={navItemClass}>
                        <ItemIcon to={item.to} group={group.id} />
                        <span className="truncate">{item.label}</span>
                        {item.to === "/notifications" && unreadNotifications > 0 && (
                          <span
                            className="ml-auto flex h-5 min-w-[20px] shrink-0 items-center justify-center rounded-full bg-rose-500 px-1.5 text-[10px] font-bold leading-none text-white"
                            aria-label={`${unreadNotifications} thông báo chưa đọc`}
                          >
                            {unreadNotifications > 99 ? "99+" : unreadNotifications}
                          </span>
                        )}
                      </NavLink>
                    ))}
                  </div>
                )}
              </div>
            );
          })}
        </nav>

        <div className="shrink-0 border-t border-white/10 p-3">
          <div className="flex items-center gap-3 rounded-xl bg-white/5 p-2.5">
            <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-blue-600 text-xs font-bold text-white">{initials}</span>
            <div className="min-w-0 flex-1">
              <p className="truncate text-xs font-bold text-white">{user?.displayName}</p>
              <p className="truncate text-[11px] text-slate-400">{ROLE_LABEL[user?.role ?? ""] ?? user?.role}</p>
            </div>
          </div>
          <LogoutButton className="mt-2 flex w-full items-center gap-2 rounded-lg px-3 py-1.5 text-xs font-medium text-slate-400 transition-colors hover:bg-white/5 hover:text-rose-300" />
        </div>
      </aside>
    </>
  );
}
