import { useEffect, useMemo, useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { LogoutButton, useAuth } from "../features/auth";
import { useUnreadNotificationCount } from "../features/notification";
import { findNav, navForRole } from "./navigation";
import { ROLE_LABEL } from "./Sidebar";

/** Portal top bar: breadcrumb, quick jump to any screen of the role (Ctrl+K), notifications and account menu. */
export function Topbar({ onOpenMenu }: { onOpenMenu: () => void }) {
  const { user } = useAuth();
  const { pathname } = useLocation();
  const unread = useUnreadNotificationCount();
  const current = findNav(pathname);
  const pageTitle = pathname === "/dashboard" ? "Tổng quan" : current?.item.label ?? "SmartLiving";

  return (
    <header className="sticky top-0 z-30 flex h-16 items-center gap-3 border-b border-slate-200 bg-white/95 px-4 backdrop-blur sm:px-6">
      <button type="button" onClick={onOpenMenu} className="rounded-lg p-2 text-slate-600 hover:bg-slate-100 lg:hidden" aria-label="Mở menu">
        <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
          <path d="M4 7h16M4 12h16M4 17h16" />
        </svg>
      </button>

      <nav aria-label="Breadcrumb" className="min-w-0">
        <ol className="flex items-center gap-1.5 text-xs text-slate-500">
          <li><Link to="/dashboard" className="hover:text-blue-700">Cổng chủ trọ</Link></li>
          {current && (
            <>
              <li aria-hidden="true">/</li>
              <li className="truncate">{current.group.title}</li>
            </>
          )}
        </ol>
        <p className="truncate text-sm font-bold text-slate-900">{pageTitle}</p>
      </nav>

      <div className="ml-auto flex items-center gap-2">
        <QuickJump role={user?.role} />
        <Link
          to="/notifications"
          className="relative flex h-9 w-9 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900"
          aria-label={unread ? `Thông báo, ${unread} chưa đọc` : "Thông báo"}
        >
          <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M18 8A6 6 0 006 8c0 7-3 9-3 9h18s-3-2-3-9M13.73 21a2 2 0 01-3.46 0" />
          </svg>
          {unread > 0 && (
            <span className="absolute right-1 top-1 flex h-4 min-w-[16px] items-center justify-center rounded-full bg-rose-500 px-1 text-[9px] font-bold text-white ring-2 ring-white">
              {unread > 9 ? "9+" : unread}
            </span>
          )}
        </Link>
        <AccountMenu />
      </div>
    </header>
  );
}

function QuickJump({ role }: { role: Parameters<typeof navForRole>[0] }) {
  const navigate = useNavigate();
  const inputRef = useRef<HTMLInputElement>(null);
  const [query, setQuery] = useState("");
  const [focused, setFocused] = useState(false);

  const items = useMemo(() => navForRole(role).flatMap((g) => g.items.map((item) => ({ ...item, group: g.title }))), [role]);
  const matches = useMemo(() => {
    const q = normalize(query.trim());
    return q ? items.filter((i) => normalize(`${i.label} ${i.group} ${i.summary}`).includes(q)).slice(0, 6) : [];
  }, [items, query]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        inputRef.current?.focus();
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  function go(to: string) {
    setQuery("");
    inputRef.current?.blur();
    navigate(to);
  }

  return (
    <div className="relative hidden md:block">
      <label className="flex w-64 items-center gap-2 rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 focus-within:border-blue-500 focus-within:bg-white lg:w-72">
        <svg className="h-4 w-4 shrink-0 text-slate-400" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
          <circle cx="11" cy="11" r="7" />
          <path d="M21 21l-4.3-4.3" />
        </svg>
        <span className="sr-only">Tìm chức năng</span>
        <input
          ref={inputRef}
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          onFocus={() => setFocused(true)}
          onBlur={() => window.setTimeout(() => setFocused(false), 120)}
          onKeyDown={(e) => {
            if (e.key === "Enter" && matches[0]) go(matches[0].to);
            if (e.key === "Escape") inputRef.current?.blur();
          }}
          placeholder="Tìm chức năng…"
          className="w-full bg-transparent text-sm text-slate-800 placeholder:text-slate-400 focus:outline-none"
        />
        <kbd className="hidden whitespace-nowrap rounded border border-slate-200 bg-white px-1.5 text-[10px] font-semibold text-slate-400 lg:inline">Ctrl K</kbd>
      </label>
      {focused && query.trim() && (
        <ul className="absolute right-0 mt-1.5 w-80 overflow-hidden rounded-xl border border-slate-200 bg-white py-1 shadow-lg" role="listbox">
          {matches.length ? (
            matches.map((m) => (
              <li key={m.to}>
                <button type="button" onMouseDown={() => go(m.to)} className="block w-full px-3 py-2 text-left hover:bg-slate-50">
                  <span className="block text-sm font-semibold text-slate-900">{m.label}</span>
                  <span className="block truncate text-xs text-slate-500">{m.group} · {m.summary}</span>
                </button>
              </li>
            ))
          ) : (
            <li className="px-3 py-3 text-sm text-slate-500">Không tìm thấy chức năng phù hợp.</li>
          )}
        </ul>
      )}
    </div>
  );
}

function AccountMenu() {
  const { user } = useAuth();
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  const canSeeProfile = navForRole(user?.role).some((g) => g.items.some((i) => i.to === "/profile"));

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => ref.current && !ref.current.contains(e.target as Node) && setOpen(false);
    window.addEventListener("mousedown", onDown);
    return () => window.removeEventListener("mousedown", onDown);
  }, [open]);

  const initials = (user?.displayName ?? "SL").split(" ").filter(Boolean).slice(-2).map((w) => w[0]).join("").toUpperCase();
  const linkClass = "block rounded-lg px-3 py-2 text-sm text-slate-700 hover:bg-slate-50";

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-haspopup="menu"
        className="flex items-center gap-2 rounded-lg py-1 pl-1 pr-2 hover:bg-slate-100"
      >
        <span className="flex h-8 w-8 items-center justify-center rounded-full bg-blue-600 text-xs font-bold text-white">{initials}</span>
        <span className="hidden text-left leading-tight sm:block">
          <span className="block max-w-[140px] truncate text-xs font-bold text-slate-900">{user?.displayName}</span>
          <span className="block text-[11px] text-slate-500">{ROLE_LABEL[user?.role ?? ""] ?? user?.role}</span>
        </span>
        <svg className="h-3.5 w-3.5 text-slate-400" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true">
          <polyline points="6 9 12 15 18 9" />
        </svg>
      </button>
      {open && (
        <div role="menu" className="absolute right-0 mt-1.5 w-60 rounded-xl border border-slate-200 bg-white p-1.5 shadow-lg">
          <div className="border-b border-slate-100 px-3 pb-2 pt-1.5">
            <p className="truncate text-sm font-bold text-slate-900">{user?.displayName}</p>
            <p className="truncate text-xs text-slate-500">{user?.email}</p>
          </div>
          <div className="py-1" onClick={() => setOpen(false)}>
            {canSeeProfile && <Link to="/profile" className={linkClass}>Hồ sơ của tôi</Link>}
            <Link to="/account/password" className={linkClass}>Đổi mật khẩu</Link>
            <Link to="/" className={linkClass}>Về trang giới thiệu</Link>
          </div>
          <div className="border-t border-slate-100 pt-1">
            <LogoutButton className="block w-full rounded-lg px-3 py-2 text-left text-sm font-medium text-rose-600 hover:bg-rose-50" />
          </div>
        </div>
      )}
    </div>
  );
}

/** Lower-case and strip Vietnamese diacritics, so "hoa don" finds "Hoá đơn". */
function normalize(text: string) {
  return text.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/g, "d");
}
