import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { Menu, X } from "lucide-react";
import { t } from "../i18n/language";

export interface PublicAccount {
  name: string;
  role: string;
}

const PORTAL_HOME: Record<string, string> = {
  ADMIN: "/admin", OWNER: "/dashboard", RESIDENT: "/my-home",
  TECHNICIAN: "/my-tasks", PROVIDER: "/provider-profile",
};

export function portalHome(role: string): string {
  return PORTAL_HOME[role] ?? "/notifications";
}

const NAV = [
  { id: "home", label: t("Trang chủ"), to: "/" },
  { id: "about", label: t("Giới thiệu"), to: "/#about" },
  { id: "features", label: t("Tính năng"), to: "/#features" },
  { id: "how", label: t("Bắt đầu"), to: "/#how" },
  { id: "faq", label: t("Hỏi đáp"), to: "/#faq" },
  { id: "contact", label: t("Liên hệ"), to: "/#contact" },
];

export function BrandMark({ className = "h-9 w-9" }: { className?: string }) {
  return <img src="/brand/logo-mark.png" alt="" aria-hidden="true" className={`shrink-0 object-contain ${className}`} />;
}

export function Wordmark({ tone = "light", className = "text-lg" }: { tone?: "light" | "dark"; className?: string }) {
  return <span className={`sl-wordmark sl-wordmark-${tone} ${className}`}>Smart<span>Living</span></span>;
}

export function PublicHeader({ active, account }: { active?: string; account?: PublicAccount }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const [section, setSection] = useState(active);
  const menuButton = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (active !== "home") return;
    const sections = NAV.map((item) => document.getElementById(item.id)).filter((el): el is HTMLElement => !!el);
    const findSection = () => {
      const atBottom = window.scrollY + window.innerHeight >= document.documentElement.scrollHeight - 2;
      const visible = sections.filter((el) => el.getBoundingClientRect().top <= 130);
      visible.sort((a, b) => b.getBoundingClientRect().top - a.getBoundingClientRect().top);
      setSection(atBottom ? "contact" : visible[0]?.id ?? "home");
    };
    findSection();
    window.addEventListener("scroll", findSection, { passive: true });
    return () => window.removeEventListener("scroll", findSection);
  }, [active]);

  useEffect(() => {
    if (!menuOpen) return;
    const close = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setMenuOpen(false);
        menuButton.current?.focus();
      }
    };
    window.addEventListener("keydown", close);
    return () => window.removeEventListener("keydown", close);
  }, [menuOpen]);

  const links = NAV.map(({ id, to, label }) => {
    const current = section === id ? "location" as const : undefined;
    return to.includes("#")
      ? <a key={id} href={to} aria-current={current} onClick={() => setMenuOpen(false)}>{label}</a>
      : <Link key={id} to={to} aria-current={current} onClick={() => { setMenuOpen(false); window.scrollTo(0, 0); }}>{label}</Link>;
  });

  return (
    <header className="sl-public-header">
      <div className="sl-spread sl-header-row">
        <Link to="/" className="sl-brand-link" onClick={() => { setMenuOpen(false); window.scrollTo(0, 0); }}>
          <BrandMark className="h-9 w-9" /><Wordmark className="text-[1.4rem]" />
        </Link>
        <nav className="sl-nav-desktop" aria-label={t("Điều hướng chính")}>{links}</nav>
        <div className="sl-header-actions">
          {account ? (
            <Link className="sl-account" to={portalHome(account.role)} aria-label={t("Vào trang quản lý của {0}", account.name)}>
              <span>{account.name.split(" ").filter(Boolean).slice(-2).map((word) => word[0]).join("").toUpperCase()}</span>
              <strong>{account.name}</strong>
            </Link>
          ) : (
            <>
              <Link className="sl-login inline-flex min-h-11 items-center rounded-md px-3 text-sm font-semibold text-slate-800 hover:bg-sky-50" to="/login">{t("Đăng nhập")}</Link>
              <Link className="sl-register inline-flex min-h-11 items-center rounded-md bg-blue-700 px-4 text-sm font-semibold text-white hover:bg-blue-800" to="/register">{t("Đăng ký")}</Link>
            </>
          )}
          <button type="button" ref={menuButton} className="sl-menu-button" aria-controls="sl-mobile-nav"
            aria-label={menuOpen ? t("Đóng menu") : t("Mở menu")} aria-expanded={menuOpen} onClick={() => setMenuOpen(!menuOpen)}>
            {menuOpen ? <X aria-hidden="true" /> : <Menu aria-hidden="true" />}
          </button>
        </div>
      </div>
      <nav id="sl-mobile-nav" hidden={!menuOpen} className="sl-mobile-nav" aria-label={t("Điều hướng di động")}>
        {links}
        {!account && <Link to="/register" onClick={() => setMenuOpen(false)}>{t("Đăng ký tài khoản")}</Link>}
      </nav>
    </header>
  );
}

export function PublicFooter() {
  return (
    <footer id="contact" className="sl-public-footer">
      <div className="sl-spread sl-footer-main">
        <div>
          <Link to="/" className="sl-brand-link" onClick={() => window.scrollTo(0, 0)}>
            <BrandMark className="h-10 w-10" /><Wordmark tone="dark" className="text-2xl" />
          </Link>
          <p>{t("Phần mềm quản lý nhà trọ cho chủ trọ")}</p>
        </div>
        <nav aria-label={t("Liên kết chân trang")}>
          <a href="/#about">{t("Giới thiệu")}</a><a href="/#features">{t("Tính năng")}</a><a href="/#faq">{t("Hỏi đáp")}</a>
        </nav>
        <div><strong>{t("Liên hệ")}</strong><a href="mailto:support@smartliving.local">support@smartliving.local</a></div>
      </div>
      <div className="sl-spread sl-footer-base">© {new Date().getFullYear()} SmartLiving</div>
    </footer>
  );
}
