import { useEffect, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { Menu, PanelTop, Search } from "lucide-react";
import { LogoutButton, useAuth } from "../features/auth";
import { useUnreadNotificationCount } from "../features/notification";
import { profileApi } from "../features/profile";
import { LanguageSwitcher } from "../shared/i18n/LanguageSwitcher";
import { findNav, homeForRole, navForRole } from "./navigation";
import { PORTAL_NAME, ROLE_LABEL } from "./Sidebar";
import { t } from "../shared/i18n/language";

/** Portal top bar: breadcrumb, quick jump to any screen of the role (Ctrl+K), notifications and account menu. */
export function Topbar({ onOpenMenu }: { onOpenMenu: () => void }) {
  const { user } = useAuth();
  const { pathname } = useLocation();
  const [accountSlot, setAccountSlot] = useState<HTMLElement | null>(null);
  useEffect(() => {
    const desktop = window.matchMedia("(min-width:1024px)");
    const position = () => setAccountSlot(desktop.matches ? document.getElementById("portal-account-slot") : null);
    position();
    desktop.addEventListener("change", position);
    return () => desktop.removeEventListener("change", position);
  }, [user?.role]);
  const unread = useUnreadNotificationCount();
  const current = findNav(pathname);
  const pageTitle = pathname === "/dashboard" ? t("Tổng quan") : current?.item.label ?? "SmartLiving";

  return (
    <header className={pathname === "/dashboard" ? "sl-topbar sl-owner-overview" : "sl-topbar"}>
      <button type="button" onClick={onOpenMenu} className="sl-topbar-icon lg:hidden" aria-controls="portal-navigation" aria-haspopup="dialog" aria-label={t("Mở menu")}>
        <Menu size={20} aria-hidden="true" />
      </button>
      {pathname === "/dashboard" && <Link to="/dashboard" className="sl-overview-brand">SmartLiving <span>{t("Cổng chủ trọ")}</span></Link>}
      <nav aria-label={t("Đường dẫn trang")} className="sl-breadcrumb">
        <Link to={homeForRole(user?.role)} title={PORTAL_NAME[user?.role ?? ""] ?? t("Cổng chủ trọ")}>
          <PanelTop size={16} aria-hidden="true" /><span>{PORTAL_NAME[user?.role ?? ""] ?? t("Cổng chủ trọ")}</span>
        </Link>
        {current && <><span className="sl-crumb-separator" aria-hidden="true">/</span>
          <span className="sl-crumb-group">{current.group.title}</span></>}
        <span className="sl-crumb-separator" aria-hidden="true">/</span>
        <span className="sl-crumb-title" aria-current="page">{pageTitle}</span>
      </nav>
      <div className="sl-topbar-controls">
        <QuickJump role={user?.role} />
        {pathname === "/dashboard" && user?.role === "OWNER" && <div id="owner-house-slot" />}
        <LanguageSwitcher className="hidden lg:inline-flex" />
        <Link
          to="/notifications"
          className="sl-topbar-icon relative"
          aria-label={unread ? t("Thông báo, {0} chưa đọc", unread) : t("Thông báo")}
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
        {accountSlot ? createPortal(<AccountMenu />, accountSlot) : <AccountMenu />}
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
      <label className="sl-topbar-search">
        <Search size={16} className="shrink-0" aria-hidden="true" />
        <span className="sr-only">{t("Tìm chức năng")}</span>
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
          placeholder={t("Tìm chức năng…")}
          className="w-full bg-transparent text-sm text-slate-800 placeholder:text-slate-400 focus:outline-none"
        />
        <kbd className="hidden whitespace-nowrap rounded border border-slate-200 bg-white px-1.5 text-[10px] font-semibold text-slate-400 lg:inline">Ctrl K</kbd>
      </label>
      {focused && query.trim() && (
        <ul className="absolute right-0 mt-1.5 w-80 overflow-hidden rounded-xl border border-slate-200 bg-white py-1 shadow-lg" role="listbox">
          {matches.length ? (
            matches.map((m) => (
              <li key={m.to}>
                <button type="button" onMouseDown={(e) => e.preventDefault()} onClick={() => go(m.to)} className="block w-full px-3 py-2 text-left hover:bg-slate-50">
                  <span className="block text-sm font-semibold text-slate-900">{m.label}</span>
                  <span className="block truncate text-xs text-slate-500">{m.group} · {m.summary}</span>
                </button>
              </li>
            ))
          ) : (
            <li className="px-3 py-3 text-sm text-slate-500">{t("Không tìm thấy chức năng phù hợp.")}</li>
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
    <span className={`${size} flex shrink-0 items-center justify-center sl-avatar-initials rounded-full text-xs font-bold`}>{initials}</span>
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
    // The logout confirmation is a <dialog> rendered in <body>, outside this menu. A press inside it must not close the
    // menu: closing unmounts the dialog before its button receives the click, so the sign-out never ran.
    const onDown = (e: MouseEvent) => {
      const target = e.target as Element | null;
      if (!ref.current || !target || ref.current.contains(target) || target.closest?.("dialog")) return;
      setOpen(false);
    };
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
        aria-label={t("Tài khoản")}
        className="sl-profile-toggle"
      >
        <Avatar url={avatar} initials={initials} size="h-8 w-8" />
        <span className="sl-profile-meta hidden text-left leading-tight sm:block">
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
              <span>{t("Về trang giới thiệu")}</span>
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
