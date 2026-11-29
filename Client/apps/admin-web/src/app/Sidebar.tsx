import { useEffect, useRef, useState } from "react";
import { Link, NavLink } from "react-router-dom";
import {
  Bell, BookOpen, Building2, CalendarDays, ChartColumn, CheckCheck, ChevronDown,
  ClipboardList, Compass, CreditCard, DoorOpen, FileCheck, FileText, Gauge, HardHat,
  House, KeyRound, LayoutDashboard, MapPin, PlugZap, Receipt, ScrollText, Send,
  ShieldCheck, Store, UserRound, Users, Wallet, Wrench, X, type LucideIcon,
} from "lucide-react";
import { useAuth } from "../features/auth";
import { BrandMark, Wordmark } from "../shared/ui/PublicChrome";
import { canSeeOverview, navForRole, type NavGroupId } from "./navigation";
import { t } from "../shared/i18n/language";

const NAV_ICONS: Record<string, LucideIcon> = {
  "/minihouses": Building2, "/rooms": DoorOpen, "/residents": Users, "/my-home": House,
  "/identity-reviews": FileCheck, "/occupancy": KeyRound, "/contracts": ScrollText,
  "/my-bills": Receipt, "/my-payments": Wallet, "/my-utilities": PlugZap, "/utility": Gauge,
  "/billing": Receipt, "/payments": CreditCard, "/maintenance": Wrench, "/maintenance/history": BookOpen,
  "/technicians": HardHat, "/my-maintenance": ClipboardList, "/my-tasks": CalendarDays,
  "/ai": ChartColumn, "/discovery": Compass, "/providers": Store, "/provider-profile": Store,
  "/local-services": MapPin, "/provider-invitations": Send, "/sponsored-services": CheckCheck,
  "/admin": ShieldCheck, "/notifications": Bell, "/profile": UserRound,
};

export const ROLE_LABEL: Record<string, string> = {
  OWNER: t("Chủ trọ"), ADMIN: t("Quản trị viên"), RESIDENT: t("Cư dân"),
  TECHNICIAN: t("Kỹ thuật viên"), PROVIDER: t("Trạm dịch vụ"),
};

export const PORTAL_NAME: Record<string, string> = {
  OWNER: t("Cổng chủ trọ"), ADMIN: t("Quản trị"), PROVIDER: t("Cổng trạm dịch vụ"),
  RESIDENT: t("Cổng cư dân"), TECHNICIAN: t("Cổng kỹ thuật viên"),
};

const navItemClass = ({ isActive }: { isActive: boolean }) => isActive ? "sl-nav-link is-active" : "sl-nav-link";

export function Sidebar({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { user } = useAuth();
  const drawer = useRef<HTMLElement>(null);
  const closeButton = useRef<HTMLButtonElement>(null);
  const [collapsedGroups, setCollapsedGroups] = useState<Partial<Record<NavGroupId, boolean>>>({});
  const groups = navForRole(user?.role)
    .map((group) => ({ ...group, items: group.items.filter((item) => !item.accountMenu) }))
    .filter((group) => group.items.length > 0);

  useEffect(() => {
    if (!open) return;
    const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const overflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    closeButton.current?.focus();
    return () => {
      document.body.style.overflow = overflow;
      opener?.focus();
    };
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const desktop = window.matchMedia("(min-width: 1024px)");
    const closeOnDesktop = () => { if (desktop.matches) onClose(); };
    desktop.addEventListener("change", closeOnDesktop);
    return () => desktop.removeEventListener("change", closeOnDesktop);
  }, [open, onClose]);

  return (
    <>
      {open && <div className="sl-nav-backdrop lg:hidden" onClick={onClose} aria-hidden="true" />}
      <aside
        id="portal-navigation" ref={drawer} className={`sl-sidebar${open ? " is-open" : ""}`}
        aria-label={t("Menu điều hướng")} role={open ? "dialog" : undefined} aria-modal={open || undefined}
        onKeyDown={(event) => {
          if (!open) return;
          if (event.key === "Escape") { event.preventDefault(); onClose(); return; }
          if (event.key !== "Tab") return;
          const targets = Array.from(event.currentTarget.querySelectorAll<HTMLElement>("a[href], button:not(:disabled)"))
            .filter(element => element.tabIndex >= 0 && element.getClientRects().length > 0);
          if (!targets.length) return;
          const first = targets[0], last = targets[targets.length - 1];
          if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
          if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
        }}
      >
        <div className="sl-nav-brand">
          <Link to="/" onClick={onClose}>
            <BrandMark className="sl-nav-mark" />
            <span><Wordmark tone="dark" className="sl-nav-wordmark" />
              <span className="sl-nav-portal">{PORTAL_NAME[user?.role ?? ""] ?? t("Cổng chủ trọ")}</span>
            </span>
          </Link>
          <button type="button" ref={closeButton} onClick={onClose} className="sl-nav-close lg:hidden" aria-label={t("Đóng menu")}>
            <X size={20} aria-hidden="true" />
          </button>
        </div>

        <nav className="sl-nav-sections" aria-label={t("Điều hướng chính")}>
          {canSeeOverview(user?.role) && (
            <NavLink to="/dashboard" end onClick={onClose} className={navItemClass}>
              <LayoutDashboard aria-hidden="true" /><span>{t("Tổng quan")}</span>
            </NavLink>
          )}
          {groups.map((group) => {
            const collapsed = !!collapsedGroups[group.id];
            return (
              <div key={group.id} className="sl-nav-group">
                <button type="button" className="sl-nav-group-title"
                  onClick={() => setCollapsedGroups((prev) => ({ ...prev, [group.id]: !prev[group.id] }))}
                  aria-expanded={!collapsed} aria-controls={`nav-group-${group.id}`}>
                  <span>{group.title}</span><ChevronDown size={14} aria-hidden="true" />
                </button>
                <div id={`nav-group-${group.id}`} hidden={collapsed}>
                  {group.items.map((item) => {
                    const Icon = NAV_ICONS[item.to] ?? FileText;
                    return (
                      <NavLink key={item.to} to={item.to} end onClick={onClose} className={navItemClass}>
                        <Icon aria-hidden="true" /><span>{item.label}</span>
                      </NavLink>
                    );
                  })}
                </div>
              </div>
            );
          })}
        </nav>
        <div id="portal-account-slot" className="sl-sidebar-personal" />
        {open && user && <Link className="sl-drawer-account" to="/profile" onClick={onClose}>
          <UserRound size={19} aria-hidden="true"/>
          <span><strong>{user.displayName}</strong><small>{ROLE_LABEL[user.role]}</small></span>
          <ChevronDown size={15} aria-hidden="true"/>
        </Link>}
      </aside>
    </>
  );
}
