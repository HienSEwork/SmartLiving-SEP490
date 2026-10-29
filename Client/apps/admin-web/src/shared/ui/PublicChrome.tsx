import { useState, type ReactNode } from "react";
import { Link } from "react-router-dom";
import { Menu, X } from "lucide-react";

// Header and footer of the public company site. It only introduces SmartLiving and leads to sign-in / sign-up.
// Pages pass the signed-in account in, so this file stays free of feature imports.

export interface PublicAccount {
  name: string;
  role: string;
}

const PORTAL_HOME: Record<string, string> = {
  ADMIN: "/dashboard",
  OWNER: "/dashboard",
  RESIDENT: "/my-maintenance",
  TECHNICIAN: "/my-tasks",
  PROVIDER: "/provider-profile",
};

/** Portal start page of a signed-in role. */
export function portalHome(role: string): string {
  return PORTAL_HOME[role] ?? "/notifications";
}

const NAV = [
  { id: "home", label: "Trang chủ", to: "/" },
  { id: "about", label: "Giới thiệu", to: "/#about" },
  { id: "features", label: "Tính năng", to: "/#features" },
  { id: "how", label: "Bắt đầu", to: "/#how" },
  { id: "faq", label: "Hỏi đáp", to: "/#faq" },
  { id: "contact", label: "Liên hệ", to: "/#contact" },
];

/** SmartLiving logo mark (house + "S"), transparent so it sits on light and dark surfaces. */
export function BrandMark({ className = "h-9 w-9" }: { className?: string }) {
  return <img src="/brand/logo-mark.png" alt="" aria-hidden="true" className={`shrink-0 object-contain ${className}`} />;
}

/** Two-tone wordmark from the logo: "Smart" in brand navy (white on dark surfaces), "Living" in brand teal. */
export function Wordmark({ tone = "light", className = "text-lg" }: { tone?: "light" | "dark"; className?: string }) {
  return (
    <span className={`font-extrabold tracking-tight ${className}`}>
      <span className={tone === "dark" ? "text-white" : "text-[#004AA8]"}>Smart</span>
      <span className="text-[#17C3A0]">Living</span>
    </span>
  );
}

/** Router link for pages, plain anchor for in-page sections so the browser scrolls to the hash. */
function NavTarget({ to, ...rest }: { to: string; className: string; onClick?: () => void; children: ReactNode }) {
  return to.includes("#") ? <a href={to} {...rest} /> : <Link to={to} {...rest} />;
}

export function PublicHeader({ active, account }: { active?: string; account?: PublicAccount }) {
  const [menuOpen, setMenuOpen] = useState(false);

  const initials = account?.name.split(" ").filter(Boolean).slice(-2).map((w) => w[0]).join("").toUpperCase();

  return (
    <header className="sticky top-0 z-40 border-b border-white/60 bg-white/70 shadow-[0_1px_0_rgba(11,31,68,0.04)] backdrop-blur-xl backdrop-saturate-150">
      <div className="mx-auto flex h-16 max-w-7xl items-center gap-4 px-4 sm:px-6 lg:px-8">
        <Link to="/" className="flex items-center gap-2.5">
          <BrandMark className="h-10 w-10" />
          <Wordmark className="text-xl" />
        </Link>

        <nav className="ml-6 hidden items-center gap-1 lg:flex" aria-label="Điều hướng chính">
          {NAV.map((item) => (
            <NavTarget
              key={item.id}
              to={item.to}
              className={`rounded-lg px-3 py-2 text-sm font-semibold transition-colors ${
                active === item.id ? "bg-blue-50 text-blue-700" : "text-slate-600 hover:text-blue-700"
              }`}
            >
              {item.label}
            </NavTarget>
          ))}
        </nav>


        <div className="ml-auto flex items-center gap-2">
          {account ? (
            <Link
              to={portalHome(account.role)}
              className="flex items-center gap-2 rounded-full border border-slate-200 py-1 pl-1 pr-3 text-sm font-semibold text-slate-700 hover:border-blue-300"
            >
              <span className="flex h-8 w-8 items-center justify-center rounded-full bg-blue-100 text-xs font-bold text-blue-700">{initials}</span>
              <span className="hidden max-w-[140px] truncate sm:inline">{account.name}</span>
            </Link>
          ) : (
            <>
              <Link to="/login" className="rounded-lg border border-blue-600 px-4 py-2 text-sm font-semibold text-blue-700 hover:bg-blue-50">
                Đăng nhập
              </Link>
              <Link to="/register" className="hidden rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 sm:inline-block">
                Đăng ký
              </Link>
            </>
          )}
          <button
            type="button"
            onClick={() => setMenuOpen((v) => !v)}
            className="flex h-9 w-9 items-center justify-center rounded-lg text-slate-600 hover:bg-slate-100 lg:hidden"
            aria-label="Mở menu"
            aria-expanded={menuOpen}
          >
            {menuOpen ? <X className="h-5 w-5" aria-hidden="true" /> : <Menu className="h-5 w-5" aria-hidden="true" />}
          </button>
        </div>
      </div>

      {menuOpen && (
        <nav className="border-t border-white/60 px-4 py-3 lg:hidden" aria-label="Điều hướng di động">
          {NAV.map((item) => (
            <NavTarget
              key={item.id}
              to={item.to}
              onClick={() => setMenuOpen(false)}
              className={`block rounded-lg px-3 py-2 text-sm font-semibold ${active === item.id ? "bg-blue-50 text-blue-700" : "text-slate-700"}`}
            >
              {item.label}
            </NavTarget>
          ))}
        </nav>
      )}
    </header>
  );
}

export function PublicFooter() {
  return (
    <footer id="contact" className="bg-[#0B1B3F] text-slate-300">
      <div className="mx-auto flex max-w-7xl flex-col gap-6 px-4 py-8 sm:px-6 md:flex-row md:items-center md:justify-between lg:px-8">
        <Link to="/" className="flex items-center gap-3">
          <BrandMark className="h-10 w-10" />
          <span>
            <Wordmark tone="dark" className="block text-lg" />
            <span className="block text-xs text-slate-400">Phần mềm quản lý nhà trọ cho chủ trọ</span>
          </span>
        </Link>
        <nav className="flex flex-wrap gap-x-6 gap-y-2 text-sm" aria-label="Liên kết chân trang">
          <a href="/#about" className="hover:text-white">Giới thiệu</a>
          <a href="/#features" className="hover:text-white">Tính năng</a>
          <a href="/#faq" className="hover:text-white">Hỏi đáp</a>
          <a href="/#terms" className="hover:text-white">Điều khoản sử dụng</a>
          <a href="/#privacy" className="hover:text-white">Chính sách bảo mật</a>
          <a href="mailto:support@smartliving.local" className="hover:text-white">support@smartliving.local</a>
        </nav>
        <p className="text-xs text-slate-400">© {new Date().getFullYear()} SmartLiving. All rights reserved.</p>
      </div>
    </footer>
  );
}
