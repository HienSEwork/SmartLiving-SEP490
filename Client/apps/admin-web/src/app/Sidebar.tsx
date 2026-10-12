import { useState } from "react";
import { Link, NavLink, useLocation } from "react-router-dom";
import { LogoutButton, MANAGEMENT_ROLES, useAuth } from "../features/auth";
import { useUnreadNotificationCount } from "../features/notification";
import { navForRole, type NavGroupId, type NavItem } from "./navigation";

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

export function Sidebar() {
  const { user } = useAuth();
  const { pathname } = useLocation();
  const groups = navForRole(user?.role);
  const unreadNotifications = useUnreadNotificationCount();

  const [collapsedGroups, setCollapsedGroups] = useState<Partial<Record<NavGroupId, boolean>>>({});

  const toggleGroup = (id: NavGroupId) => {
    setCollapsedGroups((prev) => ({ ...prev, [id]: !prev[id] }));
  };

  const navItemClass = (to: string) => {
    const isActive = pathname === to;
    if (isActive) {
      return "flex items-center gap-2.5 px-3 py-2 rounded-xl bg-[#18B878] text-white font-semibold text-[13px] shadow-sm transition-all";
    }
    return "flex items-center gap-2.5 px-3 py-1.5 rounded-xl text-[#60758A] hover:text-[#102A43] hover:bg-[#F4F8F6] font-medium text-[13px] transition-all";
  };

  return (
    <aside className="w-[270px] shrink-0 select-none">
      <div className="sticky top-5 flex h-[calc(100vh-2.5rem)] flex-col justify-between rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card">
        {/* Top Section */}
        <div className="flex flex-col min-h-0 flex-1">
          {/* Brand Logo - links to homepage */}
          <Link to="/" className="flex items-center gap-3 px-1 pt-1 pb-4 shrink-0 hover:opacity-90 transition-opacity">
            <div className="relative flex h-10 w-10 shrink-0 items-center justify-center rounded-2xl bg-[#DDF5EA] text-[#18B878]">
              <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                <path d="M9 14c0-2 2-3.5 4.5-3.5C13.5 13 12 15 10 15h-1z" />
                <path d="M10 15l2 3" />
              </svg>
            </div>
            <div>
              <div className="flex items-center gap-1">
                <span className="text-xl font-bold tracking-tight text-[#102A43]">SmartLiving</span>
              </div>
              <p className="text-[9px] font-bold tracking-[0.16em] text-[#8F9CA9] uppercase">
                BETTER HOMES. BRIGHTER LIVES.
              </p>
            </div>
          </Link>

          {/* Navigation Links with Scrollbar */}
          <nav className="flex-1 space-y-4 overflow-y-auto pr-1 text-sm pt-2" aria-label="Main Navigation">
            {/* Overview / Dashboard (management roles only) */}
            {user && MANAGEMENT_ROLES.includes(user.role) && <div>
              <NavLink to="/dashboard" end className={navItemClass("/dashboard")}>
                <svg className="h-4 w-4 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                  <path d="M9 21v-6a1 1 0 011-1h4a1 1 0 011 1v6" />
                </svg>
                <span>Overview</span>
              </NavLink>
            </div>}

            {/* Dynamic Project Documentation Groups */}
            {groups.map((group) => {
              const isCollapsed = !!collapsedGroups[group.id];
              return (
                <div key={group.id} className="space-y-1">
                  {/* Category Header */}
                  <div
                    onClick={() => toggleGroup(group.id)}
                    className="flex cursor-pointer items-center justify-between px-3 pb-1 pt-1 text-[10.5px] font-bold uppercase tracking-[0.14em] text-[#8F9CA9] hover:text-[#102A43] transition-colors"
                  >
                    <span>{group.title}</span>
                    <svg
                      className={`h-3 w-3 shrink-0 transition-transform ${isCollapsed ? "-rotate-90" : ""}`}
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth={2.5}
                      strokeLinecap="round"
                      strokeLinejoin="round"
                    >
                      <polyline points="6 9 12 15 18 9" />
                    </svg>
                  </div>

                  {/* Category Items */}
                  {!isCollapsed && (
                    <div className="space-y-0.5">
                      {group.items.map((item) => (
                        <NavLink key={item.to} to={item.to} className={navItemClass(item.to)}>
                          <ItemIcon to={item.to} group={group.id} />
                          <span className="truncate">{item.label}</span>
                          {item.to === "/notifications" && unreadNotifications > 0 && (
                            <span
                              className="ml-auto flex h-5 min-w-[20px] shrink-0 items-center justify-center rounded-full bg-rose-500 px-1.5 text-[10px] font-bold leading-none text-white"
                              title={`${unreadNotifications} thông báo chưa đọc`}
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
        </div>

        {/* Bottom User Profile Section */}
        <div className="pt-3 border-t border-[#E1E9E6] shrink-0 mt-2">
          <div className="flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-[#F7FAF8] p-2.5 transition-colors hover:border-[#18B878]/30">
            <div className="flex items-center gap-2.5 overflow-hidden">
              <img
                src="/avatar.jpg"
                alt="Nguyễn Văn Chủ"
                className="h-9 w-9 shrink-0 rounded-full border border-white object-cover shadow-sm"
                onError={(e) => {
                  e.currentTarget.src = "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=100&auto=format&fit=crop&q=80";
                }}
              />
              <div className="min-w-0 flex-1">
                <p className="truncate text-xs font-bold text-[#102A43]">
                  {user?.displayName || "Nguyễn Văn Chủ"}
                </p>
                <p className="truncate text-[10px] text-[#60758A]">
                  {user?.email || "demo@smartliving.local"}
                </p>
                <div className="mt-0.5">
                  <span className="inline-block rounded-full bg-[#DDF5EA] px-2 py-0.2 text-[9px] font-bold uppercase tracking-wider text-[#18B878]">
                    {user?.role || "OWNER"}
                  </span>
                </div>
              </div>
            </div>
            <svg className="h-4 w-4 shrink-0 text-[#8F9CA9]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
              <polyline points="9 18 15 12 9 6" />
            </svg>
          </div>

          <div className="mt-2 px-1">
            <LogoutButton className="flex w-full items-center gap-2 rounded-xl py-1.5 px-3 text-xs font-medium text-[#60758A] transition-colors hover:bg-rose-50 hover:text-rose-600" />
          </div>
        </div>
      </div>
    </aside>
  );
}



