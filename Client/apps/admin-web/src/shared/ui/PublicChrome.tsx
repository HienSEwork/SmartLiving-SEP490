import { useState, type FormEvent, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";

// Header and footer of the public site (landing, property catalogue, property detail).
// Pages pass the signed-in account in, so this file stays free of feature imports.

export interface PublicAccount {
  name: string;
  role: string;
}

const PORTAL_HOME: Record<string, string> = {
  ADMIN: "/dashboard",
  OWNER: "/minihouses",
  RESIDENT: "/my-maintenance",
  TECHNICIAN: "/my-tasks",
  PROVIDER: "/provider-profile",
};

const NAV = [
  { id: "home", label: "Trang chủ", to: "/" },
  { id: "properties", label: "Nhà & Phòng", to: "/properties" },
  { id: "services", label: "Dịch vụ", to: "/#services" },
  { id: "about", label: "Về chúng tôi", to: "/#about" },
] as const;

export function BrandMark({ className = "h-9 w-9" }: { className?: string }) {
  return (
    <span className={`flex shrink-0 items-center justify-center rounded-xl bg-blue-600 text-white ${className}`}>
      <svg className="h-[60%] w-[60%]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
        <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
        <path d="M9.5 21.5v-6h5v6" />
      </svg>
    </span>
  );
}

/** Router link for pages, plain anchor for in-page sections so the browser scrolls to the hash. */
function NavTarget({ to, ...rest }: { to: string; className: string; onClick?: () => void; children: ReactNode }) {
  return to.includes("#") ? <a href={to} {...rest} /> : <Link to={to} {...rest} />;
}

export function PublicHeader({ active, account }: { active?: (typeof NAV)[number]["id"]; account?: PublicAccount }) {
  const navigate = useNavigate();
  const [query, setQuery] = useState("");
  const [menuOpen, setMenuOpen] = useState(false);

  function onSearch(event: FormEvent) {
    event.preventDefault();
    const q = query.trim();
    navigate(q ? `/properties?q=${encodeURIComponent(q)}` : "/properties");
  }

  const initials = account?.name.split(" ").filter(Boolean).slice(-2).map((w) => w[0]).join("").toUpperCase();

  return (
    <header className="sticky top-0 z-40 border-b border-slate-200/80 bg-white/95 backdrop-blur">
      <div className="mx-auto flex h-16 max-w-7xl items-center gap-4 px-4 sm:px-6 lg:px-8">
        <Link to="/" className="flex items-center gap-2.5">
          <BrandMark />
          <span className="text-lg font-extrabold tracking-tight text-slate-900">SmartLiving</span>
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

        <form onSubmit={onSearch} className="ml-auto hidden max-w-xs flex-1 md:block" role="search">
          <label className="flex items-center gap-2 rounded-full border border-slate-200 bg-slate-50 px-4 py-2 focus-within:border-blue-500 focus-within:bg-white">
            <svg className="h-4 w-4 shrink-0 text-slate-400" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
              <circle cx="11" cy="11" r="7" />
              <path d="M21 21l-4.3-4.3" />
            </svg>
            <span className="sr-only">Tìm kiếm</span>
            <input
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Tìm kiếm nhà, phòng, dịch vụ..."
              className="w-full bg-transparent text-sm text-slate-800 placeholder:text-slate-400 focus:outline-none"
            />
          </label>
        </form>

        <div className="ml-auto flex items-center gap-2 md:ml-0">
          {account ? (
            <Link
              to={PORTAL_HOME[account.role] ?? "/notifications"}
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
            <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
              <path d="M4 7h16M4 12h16M4 17h16" />
            </svg>
          </button>
        </div>
      </div>

      {menuOpen && (
        <nav className="border-t border-slate-100 bg-white px-4 py-3 lg:hidden" aria-label="Điều hướng di động">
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
            <span className="block text-lg font-extrabold text-white">SmartLiving</span>
            <span className="block text-xs text-slate-400">Better Homes. Happier Lives.</span>
          </span>
        </Link>
        <nav className="flex flex-wrap gap-x-6 gap-y-2 text-sm" aria-label="Liên kết chân trang">
          <a href="/#about" className="hover:text-white">Về chúng tôi</a>
          <a href="/#terms" className="hover:text-white">Điều khoản sử dụng</a>
          <a href="/#privacy" className="hover:text-white">Chính sách bảo mật</a>
          <a href="mailto:support@smartliving.local" className="hover:text-white">Liên hệ</a>
        </nav>
        <p className="text-xs text-slate-400">© {new Date().getFullYear()} SmartLiving. All rights reserved.</p>
      </div>
    </footer>
  );
}
