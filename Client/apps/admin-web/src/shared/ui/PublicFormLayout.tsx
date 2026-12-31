import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { t } from "../i18n/language";

interface Props {
  title: string;
  eyebrow?: string;
  subtitle?: string;
  picture?: "corridor" | "courtyard";
  children: ReactNode;
  footer?: ReactNode;
}

/** Public account entrance, shared with service invitations. */
export function PublicFormLayout({ title, eyebrow, subtitle, picture = "corridor", children, footer }: Props) {
  const courtyard = picture === "courtyard";
  return (
    <div className="sl-access">
      <a href="#access-form" className="sl-access-skip">{t("Đến biểu mẫu")}</a>
      <div className="sl-access-page">
        <header className="sl-access-header">
          <Link to="/" className="sl-access-brand" aria-label={t("SmartLiving, trang chủ")}>
            <img src="/brand/logo-mark.png" width="43" height="43" alt="" />SmartLiving
          </Link>
          <Link to="/" className="sl-access-home">{t("Về trang chủ")}</Link>
        </header>
        <main className="sl-access-grid">
          <aside className="sl-access-story" aria-label={t("SmartLiving — Phần mềm quản lý nhà trọ")}>
            <div>
              <p className="sl-access-kicker">{t("Phần mềm quản lý nhà trọ")}</p>
              <p className="sl-access-story-title">{t("Một phòng trống.")}<br /><em>{t("Một người mới.")}</em></p>
            </div>
            <img className="sl-access-plate" src={courtyard ? "/loi-ve/san-chung.webp" : "/loi-ve/hanh-lang.webp"}
              width={courtyard ? 565 : 970} height={courtyard ? 457 : 714}
              alt={courtyard ? t("Sân chung và cầu thang của dãy trọ.") : t("Hành lang sáng và cửa phòng của dãy trọ.")} />
            <div className="sl-access-credit"><strong>SmartLiving</strong><span>{t("Quản lý nhà trọ và dịch vụ quanh nhà")}</span></div>
          </aside>
          <section id="access-form" tabIndex={-1} className="sl-access-form" aria-labelledby="access-title">
            {eyebrow && <p className="sl-access-kicker">{eyebrow}</p>}
            <h1 id="access-title">{title}</h1>
            {subtitle && <p className="sl-access-subtitle">{subtitle}</p>}
            <div className="sl-access-contents">{children}</div>
            {footer && <footer className="sl-access-footer">{footer}</footer>}
          </section>
        </main>
      </div>
    </div>
  );
}
