import type { AccountStatus, Role } from "../../features/auth/domain/auth";
import { t } from "../i18n/language";

const roleLabels: Record<Role, string> = {
  OWNER: t("Chủ trọ"), RESIDENT: t("Cư dân"), ADMIN: t("Quản trị viên"), TECHNICIAN: t("Kỹ thuật viên"), PROVIDER: t("Nhà cung cấp dịch vụ"),
};
const statusLabels: Record<AccountStatus, string> = { ACTIVE: t("Hoạt động"), LOCKED: t("Đã khóa"), UNVERIFIED: t("Chờ xác thực") };

interface Props {
  title: string;
  name: string;
  role: Role;
  email: string;
  status?: AccountStatus;
  note: string;
}

export function AccountSummary({ title, name, role, email, status, note }: Props) {
  return (
    <aside className="sl-account-card sl-account-summary">
      <h2>{title}</h2>
      <p className="sl-account-summary-name">{name}</p>
      <dl>
        <div><dt>{t("Vai trò")}</dt><dd>{roleLabels[role]}</dd></div>
        {status && <div><dt>{t("Trạng thái")}</dt><dd>{statusLabels[status]}</dd></div>}
        <div><dt>Email</dt><dd>{email}</dd></div>
      </dl>
      <p className="sl-account-note">{note}</p>
    </aside>
  );
}
