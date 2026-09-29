import { useEffect, useState } from "react";
import { NavLink, useLocation } from "react-router-dom";
import { LogoutButton, useAuth } from "../features/auth";
import { GroupIcon } from "./GroupIcon";
import { navForRole, type NavGroupId } from "./navigation";

const linkClass = ({ isActive }: { isActive: boolean }) =>
  `block rounded-lg px-3 py-1.5 ${isActive ? "bg-forest-900 text-white" : "text-slate-600 hover:bg-white hover:text-slate-900"}`;

export function Sidebar() {
  const { user } = useAuth();
  const { pathname } = useLocation();
  const groups = navForRole(user?.role);
  const activeGroup = groups.find((g) => g.items.some((i) => i.to === pathname))?.id;

  // Every group starts open; the group of the current page is always re-opened on navigation.
  const [collapsed, setCollapsed] = useState<Partial<Record<NavGroupId, boolean>>>({});
  useEffect(() => {
    if (activeGroup) setCollapsed((c) => ({ ...c, [activeGroup]: false }));
  }, [activeGroup]);

  return (
    <aside className="hidden w-60 shrink-0 md:block">
      <div className="sticky top-8 flex max-h-[calc(100vh-4rem)] flex-col">
        <p className="text-xs font-extrabold tracking-[0.16em] text-forest-700">SMARTLIVING</p>
        <h1 className="mt-1 text-lg font-semibold">Admin Web</h1>

        <nav className="mt-6 flex-1 space-y-4 overflow-y-auto pr-1 text-sm" aria-label="Main">
          <NavLink to="/" end className={linkClass}>
            <span className="flex items-center gap-2"><GroupIcon id="overview" />Overview</span>
          </NavLink>

          {groups.map((group) => {
            const open = !collapsed[group.id];
            return (
              <section key={group.id}>
                <button
                  type="button"
                  onClick={() => setCollapsed((c) => ({ ...c, [group.id]: open }))}
                  aria-expanded={open}
                  className={`flex w-full items-center gap-2 rounded-md px-3 py-1 text-[11px] font-bold uppercase tracking-[0.12em] ${
                    group.id === activeGroup ? "text-forest-700" : "text-slate-400 hover:text-slate-600"
                  }`}
                >
                  <GroupIcon id={group.id} className="h-3.5 w-3.5" />
                  <span className="flex-1 text-left">{group.title}</span>
                  <span aria-hidden="true" className={`transition-transform ${open ? "rotate-90" : ""}`}>›</span>
                </button>
                {open && (
                  <div className="mt-1 grid gap-0.5 border-l border-slate-200 pl-2 ml-4">
                    {group.items.map((item) => (
                      <NavLink key={item.to} to={item.to} className={linkClass}>
                        {item.label}
                      </NavLink>
                    ))}
                  </div>
                )}
              </section>
            );
          })}
        </nav>

        <div className="mt-4 border-t border-slate-200 pt-4 text-sm">
          <p className="truncate font-medium text-slate-800">{user?.displayName}</p>
          <p className="truncate text-xs text-slate-500">
            {user?.email} · <span className="font-semibold text-forest-700">{user?.role}</span>
          </p>
          <LogoutButton className="mt-3 rounded-lg px-3 py-1.5 text-slate-600 hover:bg-white" />
        </div>
      </div>
    </aside>
  );
}
