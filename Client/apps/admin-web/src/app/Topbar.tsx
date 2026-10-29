import { useEffect, useMemo, useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { LogoutButton, useAuth } from "../features/auth";
import { useUnreadNotificationCount } from "../features/notification";
import { profileApi } from "../features/profile";
import { findNav, homeForRole, navForRole } from "./navigation";
import { PORTAL_NAME, ROLE_LABEL } from "./Sidebar";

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
          <li><Link to={homeForRole(user?.role)} className="hover:text-blue-700">{PORTAL_NAME[user?.role ?? ""] ?? "Cổng chủ trọ"}</Link></li>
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

/** Avatar of the signed-in user; refreshed when leaving the profile page so a new photo shows at once. */
function useAvatarUrl() {
  const { authFetch } = useAuth();
  const onProfile = useLocation().pathname === "/profile";
  const [url, setUrl] = useState<string | null>(null);

  useEffect(() => {
    if (onProfile) return;
    let objectUrl: string | null = null;
    let cancelled = false;
    profileApi
      .get(authFetch)
      .then(async ({ data }) => {
        if (!data.avatarUrl || cancelled) return;
        objectUrl = await profileApi.avatarObjectUrl(authFetch, data.avatarUrl);
        if (!cancelled) setUrl(objectUrl);
      })
      .catch(() => undefined); // no profile access or no photo: initials are shown instead
    return () => {
      cancelled = true;
      if (objectUrl?.startsWith("blob:")) URL.revokeObjectURL(objectUrl);
    };
    // authFetch is stable for the session.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [onProfile]);

  return url;
}

function Avatar({ url, initials, size }: { url: string | null; initials: string; size: string }) {
  return url ? (
    <img src={url} alt="" className={`${size} shrink-0 rounded-full object-cover ring-2 ring-white`} />
  ) : (
    <span className={`${size} flex shrink-0 items-center justify-center rounded-full bg-blue-600 text-xs font-bold text-white`}>{initials}</span>
  );
}

const MENU_ICONS: Record<string, string> = {
  "/profile": "M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2M12 11a4 4 0 100-8 4 4 0 000 8z",
  "/account/password": "M7 11V7a5 5 0 0110 0v4M5 11h14v10H5z",
  "/notifications": "M18 8A6 6 0 006 8c0 7-3 9-3 9h18s-3-2-3-9M13.73 21a2 2 0 01-3.46 0",
};

function AccountMenu() {
  const { user } = useAuth();
  const unread = useUnreadNotificationCount();
  const avatar = useAvatarUrl();
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  // Profile, password and notifications: the personal screens this role may open.
  const items = navForRole(user?.role).flatMap((g) => g.items).filter((i) => i.accountMenu);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => ref.current && !ref.current.contains(e.target as Node) && setOpen(false);
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && setOpen(false);
    window.addEventListener("mousedown", onDown);
    window.addEventListener("keydown", onKey);
    return () => {
      window.removeEventListener("mousedown", onDown);
      window.removeEventListener("keydown", onKey);
    };
  }, [open]);

  const initials = (user?.displayName ?? "SL").split(" ").filter(Boolean).slice(-2).map((w) => w[0]).join("").toUpperCase();
  const linkClass = "flex items-center gap-2.5 rounded-lg px-3 py-2 text-sm text-slate-700 hover:bg-slate-50";

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-haspopup="menu"
        aria-label="Tài khoản"
        className="flex items-center gap-2 rounded-full py-1 pl-1 pr-2 hover:bg-slate-100"
      >
        <Avatar url={avatar} initials={initials} size="h-8 w-8" />
        <span className="hidden text-left leading-tight sm:block">
          <span className="block max-w-[140px] truncate text-xs font-bold text-slate-900">{user?.displayName}</span>
          <span className="block text-[11px] text-slate-500">{ROLE_LABEL[user?.role ?? ""] ?? user?.role}</span>
        </span>
        <svg className={`h-3.5 w-3.5 text-slate-400 transition-transform ${open ? "rotate-180" : ""}`} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true">
          <polyline points="6 9 12 15 18 9" />
        </svg>
      </button>
      {open && (
        <div role="menu" className="absolute right-0 z-40 mt-2 w-72 rounded-2xl border border-slate-200 bg-white p-2 shadow-xl">
          <div className="flex items-center gap-3 rounded-xl bg-slate-50 p-3">
            <Avatar url={avatar} initials={initials} size="h-11 w-11" />
            <div className="min-w-0">
              <p className="truncate text-sm font-bold text-slate-900">{user?.displayName}</p>
              <p className="truncate text-xs text-slate-500">{user?.email}</p>
              <span className="mt-1 inline-block rounded-full bg-blue-50 px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-blue-700">
                {ROLE_LABEL[user?.role ?? ""] ?? user?.role}
              </span>
            </div>
          </div>
          <div className="py-1.5" onClick={() => setOpen(false)}>
            {items.map((item) => (
              <Link key={item.to} to={item.to} role="menuitem" className={linkClass}>
                <svg className="h-4 w-4 shrink-0 text-slate-400" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  <path d={MENU_ICONS[item.to] ?? "M12 12h.01"} />
                </svg>
                <span className="flex-1">{item.label}</span>
                {item.to === "/notifications" && unread > 0 && (
                  <span className="rounded-full bg-rose-500 px-1.5 text-[10px] font-bold leading-4 text-white">{unread > 99 ? "99+" : unread}</span>
                )}
              </Link>
            ))}
            <Link to="/" role="menuitem" className={linkClass}>
              <svg className="h-4 w-4 shrink-0 text-slate-400" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5h-15A1.5 1.5 0 013 20z" />
              </svg>
              <span>Về trang giới thiệu</span>
            </Link>
          </div>
          <div className="border-t border-slate-100 pt-1.5">
            <LogoutButton className="flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-left text-sm font-medium text-rose-600 hover:bg-rose-50" />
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
